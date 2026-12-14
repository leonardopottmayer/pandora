import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { App, Button, Checkbox, Empty, Input, Progress, Radio, Skeleton, Typography, theme } from 'antd'
import { ArrowLeftOutlined, UndoOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useStudyToday } from '../hooks/useStudy'
import { studyKeys } from '../hooks/queryKeys'
import * as service from '../services/study.service'
import { ANSWERED_KINDS } from '../lib/cards'
import { RATINGS, type CheckAnswerDto, type Rating, type TodayCardDto } from '../models'
import { CardAnswer } from '../components/CardAnswer'
import { CardSource } from '../components/CardSource'

/** Cards due later today (again in 10 minutes) wait while others are ready. */
function nextCard(cards: TodayCardDto[]): TodayCardDto | undefined {
  const now = Date.now()
  return cards.find((c) => Date.parse(c.dueAt) <= now) ?? cards[0]
}

export function StudyReviewPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { token } = theme.useToken()
  const queryClient = useQueryClient()
  const [params] = useSearchParams()
  const topicId = params.get('topicId') ?? undefined
  const { data: today, isLoading } = useStudyToday(topicId)

  const [answer, setAnswer] = useState('')
  // The turned card stays put while it is rated; otherwise the card is the next one Today has ready.
  const [turned, setTurned] = useState<{ card: TodayCardDto; check: CheckAnswerDto }>()
  const card = turned?.card ?? (today && nextCard(today.cards))
  const checked = turned?.check
  // After "again" on a card with a source page, the card stays with its excerpt until the user goes on (spec §8.3).
  const [goingOver, setGoingOver] = useState(false)
  const [lastReviewId, setLastReviewId] = useState<string>()
  const [done, setDone] = useState(0)
  const startedAt = useRef(0)
  useEffect(() => {
    startedAt.current = Date.now()
  }, [card?.cardId])

  const refresh = () => queryClient.invalidateQueries({ queryKey: studyKeys.all })

  const check = useMutation({
    mutationFn: () => service.checkAnswer(card!.cardId, ANSWERED_KINDS.includes(card!.kind) ? answer : null),
    onSuccess: (check) => setTurned({ card: card!, check }),
    onError: (err) => message.error(toErrorMessage(err, t('study.review.error'))),
  })

  const rate = useMutation({
    mutationFn: (rating: Rating) =>
      service.answerCard(card!.cardId, {
        rating,
        answer: ANSWERED_KINDS.includes(card!.kind) ? answer : null,
        suggestedRating: checked?.suggestedRating ?? null,
        feedback: checked?.feedback ?? null,
        durationMs: Date.now() - startedAt.current,
      }),
    onSuccess: async (result, rating) => {
      // Today refreshes before the card is let go, so the answered one is not shown again.
      await refresh()
      setLastReviewId(result.reviewId)
      setDone((n) => n + 1)
      if (rating === 'again' && checked?.sourcePageId) setGoingOver(true)
      else next()
    },
    onError: (err) => message.error(toErrorMessage(err, t('study.review.error'))),
  })

  function next() {
    setGoingOver(false)
    setTurned(undefined)
    setAnswer('')
  }

  const undo = useMutation({
    mutationFn: () => service.undoReview(lastReviewId!),
    onSuccess: async () => {
      await refresh()
      setLastReviewId(undefined)
      setDone((n) => Math.max(0, n - 1))
      next()
      message.success(t('study.review.undone'))
    },
    onError: (err) => message.error(toErrorMessage(err, t('study.review.error'))),
  })

  // 1–4 rate once the card is turned; Enter turns it.
  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (e.target instanceof HTMLTextAreaElement || (e.target instanceof HTMLInputElement && e.key !== 'Enter')) return
      if (goingOver) {
        if (e.key === 'Enter') next()
        return
      }
      if (!checked && e.key === 'Enter' && card && !check.isPending) check.mutate()
      const rating = RATINGS[Number(e.key) - 1]
      if (checked && rating && !rate.isPending) rate.mutate(rating)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  const left = today?.cards.length ?? 0
  const suggested: Rating = checked?.suggestedRating ?? 'good'

  return (
    <div className="mx-auto flex w-full max-w-2xl flex-col gap-6">
      <div className="flex items-center justify-between gap-3">
        <Link to="/study">
          <Button type="text" icon={<ArrowLeftOutlined />}>{t('nav.studyToday')}</Button>
        </Link>
        <span className="flex items-center gap-3">
          {lastReviewId && (
            <Button icon={<UndoOutlined />} loading={undo.isPending} onClick={() => undo.mutate()}>
              {t('study.review.undo')}
            </Button>
          )}
          {left > 0 && (
            <Typography.Text type="secondary" className="tabular-nums">
              {t('study.review.left', { count: left })}
            </Typography.Text>
          )}
        </span>
      </div>
      {left + done > 0 && <Progress percent={Math.round((done / (done + left)) * 100)} showInfo={false} size="small" />}

      {isLoading ? (
        <Skeleton active />
      ) : !card ? (
        <Empty description={t(done ? 'study.review.finished' : 'study.review.nothing', { count: done })}>
          <Link to="/study"><Button type="primary">{t('study.review.back')}</Button></Link>
        </Empty>
      ) : (
        <div
          className="flex flex-col gap-5 rounded-xl p-5 sm:p-6"
          style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
        >
          <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">
            {today?.topics.find((x) => x.topicId === card.topicId)?.name}
            {card.isNew && ` · ${t('study.review.new')}`}
          </Typography.Text>
          <div className="whitespace-pre-wrap text-lg">{card.prompt.front ?? card.prompt.question ?? card.prompt.prompt}</div>

          {card.kind === 'multiple-choice' && card.prompt.multiple && (
            <Checkbox.Group
              className="flex flex-col gap-2"
              disabled={!!checked}
              value={answer ? answer.split(',').map(Number) : []}
              onChange={(v) => setAnswer((v as number[]).sort().join(','))}
              options={card.prompt.options!.map((label, i) => ({ label, value: i }))}
            />
          )}
          {card.kind === 'multiple-choice' && !card.prompt.multiple && (
            <Radio.Group
              className="flex flex-col gap-2"
              disabled={!!checked}
              value={answer === '' ? undefined : Number(answer)}
              onChange={(e) => setAnswer(String(e.target.value))}
              options={card.prompt.options!.map((label, i) => ({ label, value: i }))}
            />
          )}
          {card.kind === 'short-answer' && (
            <Input
              autoFocus
              disabled={!!checked}
              value={answer}
              onChange={(e) => setAnswer(e.target.value)}
              placeholder={t('study.review.answerPlaceholder')}
              aria-label={t('study.review.answerPlaceholder')}
            />
          )}
          {card.kind === 'explain' && (
            <Input.TextArea
              autoFocus
              disabled={!!checked}
              autoSize={{ minRows: 4, maxRows: 12 }}
              value={answer}
              onChange={(e) => setAnswer(e.target.value)}
              placeholder={t('study.review.explainPlaceholder')}
              aria-label={t('study.review.explainPlaceholder')}
            />
          )}

          {checked && <CardAnswer kind={card.kind} check={checked} answer={answer} />}

          {goingOver ? (
            <>
              <CardSource cardId={card.cardId} />
              <Button type="primary" size="large" onClick={next}>{t('study.review.goOn')}</Button>
            </>
          ) : !checked ? (
            <Button type="primary" size="large" loading={check.isPending} onClick={() => check.mutate()}>
              {t(ANSWERED_KINDS.includes(card.kind) ? 'study.review.check' : 'study.review.show')}
            </Button>
          ) : (
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
              {RATINGS.map((r, i) => (
                <Button
                  key={r}
                  size="large"
                  type={r === suggested ? 'primary' : 'default'}
                  danger={r === 'again'}
                  loading={rate.isPending && rate.variables === r}
                  disabled={rate.isPending}
                  onClick={() => rate.mutate(r)}
                >
                  {t(`study.rating.${r}`)} <span className="hidden opacity-60 sm:inline">{i + 1}</span>
                </Button>
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  )
}
