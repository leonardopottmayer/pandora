import { useEffect, useRef, useState, type ReactNode, type Ref } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, theme } from 'antd'
import { FullscreenExitOutlined, FullscreenOutlined } from '@ant-design/icons'
import './jarvis.css'

export type OrbState = 'idle' | 'listening' | 'thinking' | 'speaking'

export type LogKind = 'you' | 'round' | 'tool' | 'reply' | 'error' | 'voice'

export interface LogLine {
  id: number
  at: Date
  kind: LogKind
  text: string
}

interface JarvisViewProps {
  state: OrbState
  name: string
  log: LogLine[]
  /** What the model is writing right now, shown as the log's last line. */
  live: string
  /** The orb's element, whose `--level` follows the voice while it speaks. */
  orbRef: Ref<HTMLDivElement>
  composer: ReactNode
}

/** The assistant as a living orb, with what it is doing printed beside it. */
export function JarvisView({ state, name, log, live, orbRef, composer }: JarvisViewProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()

  const kindColor: Record<LogKind, string> = {
    you: token.colorText,
    round: token.colorTextTertiary,
    tool: token.colorPrimaryText,
    reply: token.colorText,
    error: token.colorError,
    voice: token.colorTextTertiary,
  }

  const scrollRef = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const el = scrollRef.current
    if (el) el.scrollTop = el.scrollHeight
  }, [log.length, live])

  // Maximized, the orb takes the whole screen (the browser's full screen when it allows it).
  const [maximized, setMaximized] = useState(false)
  const stageRef = useRef<HTMLDivElement>(null)
  function maximize() {
    setMaximized(true)
    void stageRef.current?.requestFullscreen?.().catch(() => undefined)
  }
  function restore() {
    setMaximized(false)
    if (document.fullscreenElement) void document.exitFullscreen().catch(() => undefined)
  }
  useEffect(() => {
    if (!maximized) return
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && setMaximized(false)
    // Esc in the browser's full screen leaves it without a keydown: follow it back.
    const onFullscreen = () => !document.fullscreenElement && setMaximized(false)
    window.addEventListener('keydown', onKey)
    document.addEventListener('fullscreenchange', onFullscreen)
    return () => {
      window.removeEventListener('keydown', onKey)
      document.removeEventListener('fullscreenchange', onFullscreen)
    }
  }, [maximized])

  // On the stage, the newest line of the reply reads like a caption under the orb.
  const caption = live || [...log].reverse().find((line) => line.kind === 'reply' || line.kind === 'error')?.text

  return (
    <div className="flex h-[calc(100dvh-310px)] min-h-[420px] flex-col">
      <div className="grid min-h-0 flex-1 grid-cols-1 md:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)]">
        <div
          ref={stageRef}
          className={`relative flex flex-col items-center justify-center gap-5 p-6 ${maximized ? 'jarvis-stage' : ''}`}
        >
          <Button
            type="text"
            className="!absolute right-3 top-3"
            icon={maximized ? <FullscreenExitOutlined /> : <FullscreenOutlined />}
            title={t(maximized ? 'assistant.jarvis.restore' : 'assistant.jarvis.maximize')}
            aria-label={t(maximized ? 'assistant.jarvis.restore' : 'assistant.jarvis.maximize')}
            onClick={maximized ? restore : maximize}
          />
          <div ref={orbRef} className="jarvis-orb" data-state={state} aria-hidden>
            <div className="jarvis-orb__halo" />
            <div className="jarvis-orb__halo jarvis-orb__halo--late" />
            <div className="jarvis-orb__ring jarvis-orb__ring--outer" />
            <div className="jarvis-orb__ring" />
            <div className="jarvis-orb__core" />
          </div>
          <div className="text-center" role="status">
            <div className="text-xs uppercase tracking-[0.2em]" style={{ color: token.colorTextTertiary }}>
              {name}
            </div>
            <div style={{ color: token.colorTextSecondary }}>{t(`assistant.jarvis.state.${state}`)}</div>
          </div>
          {maximized && (
            <>
              {caption && <div className="jarvis-stage__caption">{caption}</div>}
              <div className="jarvis-stage__composer">{composer}</div>
            </>
          )}
        </div>

        <div
          ref={scrollRef}
          className="jarvis-log min-h-0 overflow-y-auto border-t border-solid p-4 md:border-l md:border-t-0"
          style={{ borderColor: token.colorBorderSecondary, background: token.colorFillQuaternary }}
          aria-label={t('assistant.jarvis.log')}
        >
          {log.length === 0 && !live && <div style={{ color: token.colorTextTertiary }}>{t('assistant.jarvis.empty')}</div>}
          {log.map((line) => (
            <div key={line.id} className="flex gap-3">
              <span className="shrink-0 tabular-nums" style={{ color: token.colorTextQuaternary }}>
                {line.at.toLocaleTimeString(undefined, { hour12: false })}
              </span>
              <span className="shrink-0 w-12" style={{ color: token.colorTextTertiary }}>
                {t(`assistant.jarvis.kind.${line.kind}`)}
              </span>
              <span className="min-w-0 whitespace-pre-wrap break-words" style={{ color: kindColor[line.kind] }}>
                {line.text}
              </span>
            </div>
          ))}
          {state === 'thinking' && (
            <div className="flex gap-3">
              <span className="shrink-0 tabular-nums invisible">00:00:00</span>
              <span className="shrink-0 w-12" style={{ color: token.colorTextTertiary }}>
                {t('assistant.jarvis.kind.reply')}
              </span>
              <span className="jarvis-log__cursor min-w-0 whitespace-pre-wrap break-words">{live}</span>
            </div>
          )}
        </div>
      </div>
      {!maximized && composer}
    </div>
  )
}
