import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Input, InputNumber, Progress, Segmented, Select, Spin, Switch, Typography } from 'antd'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { SettingRow } from '@/components/settings/SettingRow'
import { toErrorMessage } from '@/lib/api/envelope'
import { AccountSelect } from '@/modules/integrations/components/AccountSelect'
import type {
  AssistantProfile,
  ConfirmationLevel,
  PersonaGender,
  PersonaStyle,
  ReachabilityResult,
  SpeechRegister,
  VoiceMode,
  VoiceReply,
} from '../models'
import { VOICE_SPEEDS, speedLabel } from '../models'
import { play } from '../services/assistant.service'
import {
  useAssistantProfile,
  useAssistantProviders,
  useAssistantUsage,
  useAssistantVoices,
  useSpeak,
  useSaveAssistantProfile,
  useTestProvider,
} from '../hooks/useAssistant'

export function AssistantSettingsPage() {
  const { t, i18n } = useTranslation()
  const { message } = App.useApp()

  const { data: profile, isLoading, error: profileError } = useAssistantProfile()
  const { data: providers, error: providersError } = useAssistantProviders()
  const { data: usage } = useAssistantUsage()
  const { data: voices } = useAssistantVoices()
  const speak = useSpeak()
  const saveProfile = useSaveAssistantProfile()
  const testProvider = useTestProvider()

  const [provider, setProvider] = useState('gemini')
  const [chatAccountId, setChatAccountId] = useState<string | null>(null)
  const [model, setModel] = useState('')
  const [isEnabled, setIsEnabled] = useState(false)
  const [localeOverride, setLocaleOverride] = useState<string | null>(null)
  const [confirmationLevel, setConfirmationLevel] = useState<ConfirmationLevel>('balanced')
  const [assistantName, setAssistantName] = useState('Pandora')
  const [personaStyle, setPersonaStyle] = useState<PersonaStyle>('plain')
  const [humorLevel, setHumorLevel] = useState(1)
  const [personaNotes, setPersonaNotes] = useState('')
  const [personaGender, setPersonaGender] = useState<PersonaGender>('feminine')
  const [speechRegister, setSpeechRegister] = useState<SpeechRegister>('standard')
  const [personaAge, setPersonaAge] = useState<number | null>(null)
  const [slangNotes, setSlangNotes] = useState('')
  const [explainSlang, setExplainSlang] = useState(false)
  const [shareAgenda, setShareAgenda] = useState(false)
  const [shareFinances, setShareFinances] = useState(false)
  const [shareNotes, setShareNotes] = useState(false)
  const [monthlyTokenBudget, setMonthlyTokenBudget] = useState<number | null>(null)
  const [voiceMode, setVoiceMode] = useState<VoiceMode>('off')
  const [voiceReply, setVoiceReply] = useState<VoiceReply>('when-spoken')
  const [voiceName, setVoiceName] = useState<string | null>(null)
  const [voiceSpeed, setVoiceSpeed] = useState(1)
  const [testResult, setTestResult] = useState<ReachabilityResult | null>(null)

  // Seed the form whenever the saved profile (or its defaults) arrives — adjusted during render
  // rather than in an effect, so the form never paints with the stale values first.
  const [seededFrom, setSeededFrom] = useState<AssistantProfile | undefined>(undefined)
  if (profile && profile !== seededFrom) {
    setSeededFrom(profile)
    setProvider(profile.provider)
    setChatAccountId(profile.chatAccountId)
    setModel(profile.model)
    setIsEnabled(profile.isEnabled)
    setLocaleOverride(profile.localeOverride)
    setConfirmationLevel(profile.confirmationLevel)
    setAssistantName(profile.assistantName)
    setPersonaStyle(profile.personaStyle)
    setHumorLevel(profile.humorLevel)
    setPersonaNotes(profile.personaNotes ?? '')
    setPersonaGender(profile.personaGender)
    setSpeechRegister(profile.speechRegister)
    setPersonaAge(profile.personaAge)
    setSlangNotes(profile.slangNotes ?? '')
    setExplainSlang(profile.explainSlang)
    setShareAgenda(profile.shareAgenda)
    setShareFinances(profile.shareFinances)
    setShareNotes(profile.shareNotes)
    setMonthlyTokenBudget(profile.monthlyTokenBudget)
    setVoiceMode(profile.voiceMode)
    setVoiceReply(profile.voiceReply)
    setVoiceName(profile.voiceName)
    setVoiceSpeed(profile.voiceSpeed)
  }

  const selectedProvider = (providers ?? []).find((p) => p.provider === provider)
  const keyConfigured = (selectedProvider?.keyCount ?? 0) > 0

  async function handleSave() {
    if (!model.trim()) {
      message.error(t('assistant.settings.modelRequired'))
      return
    }
    try {
      await saveProfile.mutateAsync({
        provider,
        chatAccountId,
        model: model.trim(),
        isEnabled,
        localeOverride,
        confirmationLevel,
        assistantName: assistantName.trim() || 'Pandora',
        personaStyle,
        humorLevel,
        personaNotes: personaNotes.trim() || null,
        personaGender,
        speechRegister,
        personaAge,
        slangNotes: slangNotes.trim() || null,
        explainSlang,
        voiceMode,
        voiceReply,
        voiceName,
        voiceSpeed,
        shareAgenda,
        shareFinances,
        shareNotes,
        monthlyTokenBudget,
      })
      message.success(t('assistant.settings.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('assistant.settings.saveError')))
    }
  }

  async function handleListen() {
    try {
      void play(await speak.mutateAsync({ text: t('assistant.settings.voiceSample', { name: assistantName || 'Pandora' }), voice: voiceName }), undefined, undefined, voiceSpeed)
    } catch (err) {
      message.error(toErrorMessage(err, t('assistant.settings.voiceError')))
    }
  }

  async function handleTest() {
    setTestResult(null)
    try {
      const result = await testProvider.mutateAsync({ provider, accountId: chatAccountId, model: model.trim() || undefined })
      setTestResult(result)
    } catch (err) {
      message.error(toErrorMessage(err, t('assistant.settings.test.error')))
    }
  }

  const providerOptions = (providers ?? []).map((p) => ({ label: p.displayName, value: p.provider }))

  const loadError = profileError ?? providersError
  if (loadError) return <Alert type="error" showIcon title={loadError.message} />

  if (isLoading) {
    return (
      <div className="mx-auto flex max-w-3xl justify-center py-16">
        <Spin />
      </div>
    )
  }

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-6">
      <PageHeading title={t('assistant.settings.title')} description={t('assistant.settings.intro')} />

      <SettingsSection>
        <SettingRow
          label={t('assistant.settings.enabledLabel')}
          description={t('assistant.settings.enabledDesc')}
          control={<Switch checked={isEnabled} onChange={setIsEnabled} />}
        />
      </SettingsSection>

      <Alert
        type="info"
        showIcon
        title={t('assistant.settings.privacyTitle')}
        description={t('assistant.settings.privacyDesc')}
      />

      <SettingsSection title={t('assistant.settings.groupSharing')}>
        <SettingRow
          label={t('assistant.settings.shareAgendaLabel')}
          description={t('assistant.settings.shareAgendaDesc')}
          control={<Switch checked={shareAgenda} onChange={setShareAgenda} />}
        />
        <SettingRow
          label={t('assistant.settings.shareFinancesLabel')}
          description={t('assistant.settings.shareFinancesDesc')}
          control={<Switch checked={shareFinances} onChange={setShareFinances} />}
        />
        <SettingRow
          label={t('assistant.settings.shareNotesLabel')}
          description={t('assistant.settings.shareNotesDesc')}
          control={<Switch checked={shareNotes} onChange={setShareNotes} />}
        />
      </SettingsSection>

      <SettingsSection title={t('assistant.settings.groupVoice')}>
        <SettingRow
          label={t('assistant.settings.voiceModeLabel')}
          description={t('assistant.settings.voiceModeDesc')}
          control={
            <Segmented<VoiceMode>
              value={voiceMode}
              onChange={setVoiceMode}
              options={[
                { label: t('assistant.settings.voiceModeOff'), value: 'off' },
                { label: t('assistant.settings.voiceModeTts'), value: 'tts' },
              ]}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.voiceReplyLabel')}
          description={t('assistant.settings.voiceReplyDesc')}
          control={
            <Segmented<VoiceReply>
              value={voiceReply}
              onChange={setVoiceReply}
              disabled={voiceMode === 'off'}
              options={[
                { label: t('assistant.settings.voiceReplyWhenSpoken'), value: 'when-spoken' },
                { label: t('assistant.settings.voiceReplyAlways'), value: 'always' },
              ]}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.voiceNameLabel')}
          description={t('assistant.settings.voiceNameDesc')}
          control={
            <div className="flex w-full min-w-56 gap-2 sm:w-64">
              <Select<string>
                className="min-w-0 flex-1"
                allowClear
                value={voiceName ?? undefined}
                onChange={(v) => setVoiceName(v ?? null)}
                placeholder={t('assistant.settings.voiceNameDefault')}
                options={(voices ?? [])
                  .filter((v) => v.gender === personaGender)
                  .map((v) => ({ label: `${v.name} · ${v.character}`, value: v.name }))}
              />
              <Button loading={speak.isPending} onClick={handleListen}>
                {t('assistant.settings.voiceListen')}
              </Button>
            </div>
          }
        />
        <SettingRow
          label={t('assistant.settings.voiceSpeedLabel')}
          description={t('assistant.settings.voiceSpeedDesc')}
          control={
            <Segmented<number>
              value={voiceSpeed}
              onChange={setVoiceSpeed}
              disabled={voiceMode === 'off'}
              options={VOICE_SPEEDS.map((s) => ({ label: speedLabel(s, i18n.language), value: s }))}
            />
          }
        />
      </SettingsSection>

      <SettingsSection title={t('assistant.settings.groupUsage')}>
        <SettingRow
          label={t('assistant.settings.usageLabel')}
          description={
            usage
              ? t('assistant.settings.usageDesc', {
                  turns: usage.turns,
                  prompt: usage.promptTokens.toLocaleString(),
                  cached: usage.cachedPromptTokens.toLocaleString(),
                  output: usage.completionTokens.toLocaleString(),
                  thinking: usage.thinkingTokens.toLocaleString(),
                })
              : undefined
          }
          control={
            usage && (
              <div className="flex w-full min-w-56 flex-col gap-1 sm:w-64">
                <Typography.Text strong>
                  {usage.budget
                    ? t('assistant.settings.usageOfBudget', {
                        used: usage.used.toLocaleString(),
                        budget: usage.budget.toLocaleString(),
                      })
                    : t('assistant.settings.usageNoBudget', { used: usage.used.toLocaleString() })}
                </Typography.Text>
                {usage.budget && (
                  <Progress
                    percent={Math.min(100, Math.round((usage.used * 100) / usage.budget))}
                    status={usage.used >= usage.budget ? 'exception' : 'normal'}
                    size="small"
                  />
                )}
                {usage.budget && usage.overBudgetAllowed && (
                  <Typography.Text type="warning">{t('assistant.settings.usageOverAllowed')}</Typography.Text>
                )}
              </div>
            )
          }
        />
        <SettingRow
          label={t('assistant.settings.budgetLabel')}
          description={t('assistant.settings.budgetDesc')}
          control={
            <InputNumber<number>
              className="w-full min-w-56 sm:w-64"
              min={1}
              step={100000}
              value={monthlyTokenBudget}
              onChange={(v) => setMonthlyTokenBudget(v ?? null)}
              placeholder={t('assistant.settings.budgetNone')}
            />
          }
        />
      </SettingsSection>

      <SettingsSection title={t('assistant.settings.groupModel')}>
        <SettingRow
          label={t('assistant.settings.providerLabel')}
          description={t('assistant.settings.providerDesc')}
          control={
            <Select
              className="w-full min-w-56 sm:w-64"
              value={provider}
              onChange={(next: string) => {
                setProvider(next)
                setChatAccountId(null)
              }}
              options={providerOptions.length > 0 ? providerOptions : [{ label: 'Google Gemini', value: 'gemini' }]}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.accountLabel')}
          description={t('assistant.settings.accountDesc')}
          control={
            <AccountSelect
              className="w-full min-w-56 sm:w-64"
              providers={[provider]}
              authKind="api-key"
              value={chatAccountId}
              onChange={setChatAccountId}
              redirectAfter="/settings/assistant"
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.modelLabel')}
          description={t('assistant.settings.modelDesc')}
          control={
            <Input
              className="w-full min-w-56 sm:w-64"
              value={model}
              onChange={(e) => setModel(e.target.value)}
              placeholder="gemini-3.6-flash"
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.testLabel')}
          description={t('assistant.settings.testDesc')}
          control={
            <Button loading={testProvider.isPending} onClick={handleTest}>
              {t('assistant.settings.test.button')}
            </Button>
          }
        />
      </SettingsSection>

      {!keyConfigured && (
        <Alert
          type="warning"
          showIcon
          title={t('assistant.settings.noKeyTitle')}
          description={<Link to="/integrations/connections">{t('assistant.settings.noKeyAction')}</Link>}
        />
      )}

      {testResult &&
        (testResult.ok ? (
          <Alert
            type="success"
            showIcon
            title={t('assistant.settings.test.ok', { latency: testResult.latencyMs })}
            description={testResult.reply ?? undefined}
          />
        ) : (
          <Alert
            type={testResult.errorKind === 'unreachable' ? 'warning' : 'error'}
            showIcon
            title={t(`assistant.settings.test.kind.${testResult.errorKind ?? 'rejected'}`)}
            description={testResult.error ?? undefined}
          />
        ))}

      <SettingsSection title={t('assistant.settings.groupPersona')}>
        <SettingRow
          label={t('assistant.settings.nameLabel')}
          description={t('assistant.settings.nameDesc')}
          control={
            <Input
              className="w-full min-w-56 sm:w-64"
              value={assistantName}
              maxLength={40}
              onChange={(e) => setAssistantName(e.target.value)}
              placeholder="Pandora"
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.genderLabel')}
          description={t('assistant.settings.genderDesc')}
          control={
            <Segmented<PersonaGender>
              value={personaGender}
              onChange={setPersonaGender}
              options={[
                { label: t('assistant.settings.genderFeminine'), value: 'feminine' },
                { label: t('assistant.settings.genderMasculine'), value: 'masculine' },
              ]}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.styleLabel')}
          description={t('assistant.settings.styleDesc')}
          control={
            <Select<PersonaStyle>
              className="w-full min-w-56 sm:w-64"
              value={personaStyle}
              onChange={setPersonaStyle}
              options={(['plain', 'witty', 'sarcastic', 'buddy', 'butler'] as const).map((style) => ({
                label: t(`assistant.settings.styles.${style}`),
                value: style,
              }))}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.humorLabel')}
          description={t('assistant.settings.humorDesc')}
          control={
            <Segmented<number>
              value={humorLevel}
              onChange={setHumorLevel}
              options={[0, 1, 2, 3].map((level) => ({ label: t(`assistant.settings.humor${level}`), value: level }))}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.registerLabel')}
          description={t('assistant.settings.registerDesc')}
          control={
            <Segmented<SpeechRegister>
              value={speechRegister}
              onChange={setSpeechRegister}
              options={(['formal', 'standard', 'casual'] as const).map((register) => ({
                label: t(`assistant.settings.registers.${register}`),
                value: register,
              }))}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.ageLabel')}
          description={t('assistant.settings.ageDesc')}
          control={
            <InputNumber<number>
              className="w-full min-w-56 sm:w-64"
              min={1}
              max={120}
              value={personaAge}
              onChange={(v) => setPersonaAge(v ?? null)}
              placeholder={t('assistant.settings.ageNone')}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.slangLabel')}
          description={t('assistant.settings.slangDesc')}
          control={
            <Input.TextArea
              className="w-full min-w-56 sm:w-64"
              value={slangNotes}
              maxLength={1000}
              showCount
              autoSize={{ minRows: 3, maxRows: 8 }}
              onChange={(e) => setSlangNotes(e.target.value)}
              placeholder={t('assistant.settings.slangPlaceholder')}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.explainSlangLabel')}
          description={t('assistant.settings.explainSlangDesc')}
          control={<Switch checked={explainSlang} onChange={setExplainSlang} />}
        />
        <SettingRow
          label={t('assistant.settings.notesLabel')}
          description={t('assistant.settings.notesDesc')}
          control={
            <Input.TextArea
              className="w-full min-w-56 sm:w-64"
              value={personaNotes}
              maxLength={500}
              showCount
              autoSize={{ minRows: 2, maxRows: 5 }}
              onChange={(e) => setPersonaNotes(e.target.value)}
              placeholder={t('assistant.settings.notesPlaceholder')}
            />
          }
        />
      </SettingsSection>

      <SettingsSection title={t('assistant.settings.groupBehavior')}>
        <SettingRow
          label={t('assistant.settings.confirmationLabel')}
          description={t('assistant.settings.confirmationDesc')}
          control={
            <Segmented<ConfirmationLevel>
              value={confirmationLevel}
              onChange={setConfirmationLevel}
              options={[
                { label: t('assistant.settings.confirmStrict'), value: 'strict' },
                { label: t('assistant.settings.confirmBalanced'), value: 'balanced' },
                { label: t('assistant.settings.confirmTrusting'), value: 'trusting' },
              ]}
            />
          }
        />
        <SettingRow
          label={t('assistant.settings.localeLabel')}
          description={t('assistant.settings.localeDesc')}
          control={
            <Select
              className="w-full min-w-56 sm:w-64"
              value={localeOverride ?? ''}
              onChange={(v) => setLocaleOverride(v === '' ? null : v)}
              options={[
                { label: t('assistant.settings.localeAccount'), value: '' },
                { label: 'Português (pt-BR)', value: 'pt-BR' },
                { label: 'English (en)', value: 'en' },
              ]}
            />
          }
        />
      </SettingsSection>

      <div>
        <Button type="primary" loading={saveProfile.isPending} onClick={handleSave}>
          {t('assistant.settings.save')}
        </Button>
      </div>
    </div>
  )
}
