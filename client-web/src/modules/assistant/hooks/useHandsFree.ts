import { useEffect, useRef, useState } from 'react'
import type { MicVAD } from '@ricky0123/vad-web'
import { pcmToWav } from './useVoiceRecorder'

/** Where the voice detector's model, worklet and ONNX runtime are served (copied there by the Vite build). */
const ASSETS = '/vad/'

interface HandsFreeOptions {
  /** Whether a turn is still running: an utterance said meanwhile waits for it, and the latest one wins. */
  busy: boolean
  /** The user started talking (not a cough or a click): the page cuts the assistant's voice. */
  onSpeechStart: () => void
  /** The user paused after an utterance (and no turn is running): it comes as 16 kHz mono WAV. */
  onUtterance: (wav: Blob) => void
}

/**
 * Hands-free ("Mãos livres"): the microphone stays open and a voice detector running in the browser
 * (Silero VAD) finds where each utterance starts and ends, so nothing needs clicking. The browser's echo
 * cancellation keeps the assistant's own voice from counting as the user's.
 */
export function useHandsFree({ busy, ...handlers }: HandsFreeOptions) {
  const [active, setActive] = useState(false)
  const [starting, setStarting] = useState(false)
  // Whether the user is talking right now.
  const [hearing, setHearing] = useState(false)
  const vadRef = useRef<MicVAD | null>(null)
  const handlersRef = useRef(handlers)
  // The turn's tools may already be acting, so an utterance said during a turn waits for it rather than
  // cancelling it.
  const busyRef = useRef(busy)
  const queuedRef = useRef<Blob | null>(null)
  useEffect(() => {
    handlersRef.current = handlers
    busyRef.current = busy
    if (!busy && queuedRef.current) {
      const wav = queuedRef.current
      queuedRef.current = null
      handlersRef.current.onUtterance(wav)
    }
  })

  /** Opens the microphone (throws when it is denied) and starts listening. */
  async function start() {
    setStarting(true)
    try {
      // Loaded on first use: the detector and its runtime stay out of the page until then.
      const { MicVAD } = await import('@ricky0123/vad-web')
      const vad = await MicVAD.new({
        model: 'v5',
        baseAssetPath: ASSETS,
        onnxWASMBasePath: ASSETS,
        // One thread: several need a cross-origin-isolated page, which this one is not.
        ortConfig: (ort) => {
          ort.env.wasm.numThreads = 1
        },
        redemptionMs: 800, // the pause that ends an utterance
        minSpeechMs: 300, // shorter is a cough or a click
        preSpeechPadMs: 300, // keep the start of the first word
        getStream: () =>
          navigator.mediaDevices.getUserMedia({
            audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true, autoGainControl: true },
          }),
        onSpeechStart: () => setHearing(true),
        onSpeechRealStart: () => handlersRef.current.onSpeechStart(),
        onVADMisfire: () => setHearing(false),
        onSpeechEnd: (audio) => {
          setHearing(false)
          const wav = pcmToWav(audio)
          if (busyRef.current) queuedRef.current = wav
          else handlersRef.current.onUtterance(wav)
        },
      })
      await vad.start()
      vadRef.current = vad
      setActive(true)
    } finally {
      setStarting(false)
    }
  }

  /** Closes the microphone. */
  async function stop() {
    const vad = vadRef.current
    vadRef.current = null
    queuedRef.current = null
    setActive(false)
    setHearing(false)
    await vad?.destroy()
  }

  // Leaving the page closes the microphone.
  useEffect(() => () => void vadRef.current?.destroy(), [])

  return { active, starting, hearing, start, stop }
}
