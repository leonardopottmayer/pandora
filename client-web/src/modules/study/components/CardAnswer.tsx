import { useTranslation } from 'react-i18next'
import { Alert, Typography, theme } from 'antd'
import { CheckCircleFilled, CloseCircleFilled } from '@ant-design/icons'
import type { CardKind, CheckAnswerDto, ExplainContent, MultipleChoiceContent, ShortAnswerContent, BasicContent } from '../models'

/** The back of a card after the check: the right answer, and how the given one compared. */
export function CardAnswer({ kind, check, answer }: { kind: CardKind; check: CheckAnswerDto; answer: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const rating = check.suggestedRating
  const verdict = rating ? (
    <Alert
      type={rating === 'again' ? 'error' : rating === 'hard' ? 'warning' : 'success'}
      showIcon
      title={t(rating === 'again' ? 'study.review.wrong' : rating === 'hard' ? 'study.review.partly' : 'study.review.right')}
      description={check.feedback ?? undefined}
    />
  ) : check.graderFailed ? (
    <Alert type="info" showIcon title={t('study.review.graderFailed')} />
  ) : null

  if (kind === 'multiple-choice') {
    const c = check.content as MultipleChoiceContent
    const picked = new Set(answer ? answer.split(',').map(Number) : [])
    return (
      <div className="flex flex-col gap-3">
        {verdict}
        <ul className="m-0 flex list-none flex-col gap-1 p-0">
          {c.options.map((option, i) => {
            const right = c.correct.includes(i)
            return (
              <li key={i} className="flex items-center gap-2" style={{ color: right ? token.colorSuccess : picked.has(i) ? token.colorError : undefined }}>
                {right ? <CheckCircleFilled /> : picked.has(i) ? <CloseCircleFilled /> : <span className="inline-block w-[14px]" />}
                {option}
              </li>
            )
          })}
        </ul>
        {c.explanation && <Typography.Paragraph type="secondary" className="!mb-0 whitespace-pre-wrap">{c.explanation}</Typography.Paragraph>}
      </div>
    )
  }

  const back =
    kind === 'basic' ? (check.content as BasicContent).back
    : kind === 'short-answer' ? (check.content as ShortAnswerContent).answer
    : null

  return (
    <div className="flex flex-col gap-3 border-0 border-t border-solid pt-4" style={{ borderColor: token.colorBorderSecondary }}>
      {verdict}
      {back !== null ? (
        <div className="whitespace-pre-wrap text-base">{back}</div>
      ) : (
        <div>
          <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">{t('study.review.keyPoints')}</Typography.Text>
          <ul className="mb-0 mt-1 pl-5">
            {(check.content as ExplainContent).keyPoints.map((p, i) => <li key={i}>{p}</li>)}
          </ul>
        </div>
      )}
    </div>
  )
}
