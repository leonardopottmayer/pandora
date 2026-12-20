import { useTranslation } from 'react-i18next'
import { App, Button, Tag, Tooltip, Typography, theme } from 'antd'
import { DislikeFilled, DislikeOutlined, FileAddOutlined, LikeFilled, LikeOutlined, StarFilled, StarOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { timeAgo } from '@/lib/timeAgo'
import { useMarkItem, useSaveToNotes } from '../hooks/useRadar'
import { filterReason, formatDuration } from '../lib/radar'
import type { FeedItemDto, MarkItemRequest, RadarDto } from '../models'

/** One item of the feed: where it came from, what it is, and the marks that teach the radar. */
/** `others`: the rest of the same story (R4), shown as links under the card. */
export function FeedCard({ item, radar, others = [] }: { item: FeedItemDto; radar?: RadarDto; others?: FeedItemDto[] }) {
  const { t, i18n } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const mark = useMarkItem()
  const toNotes = useSaveToNotes()
  const duration = formatDuration(item.extra.durationSeconds)
  const hidden = item.filterReason ? filterReason(item.filterReason) : null
  const when = item.publishedAt ?? item.createdAt
  const lowRelevance = !!radar && item.relevance != null && item.relevance < radar.minRelevance
  const lowQuality = !!radar && item.quality != null && item.quality < radar.minQuality

  function send(body: MarkItemRequest) {
    mark.mutate({ id: item.id, body }, { onError: (err) => message.error(toErrorMessage(err, t('radar.saveError'))) })
  }

  return (
    <article
      className="flex flex-col gap-3 rounded-xl p-3 sm:flex-row"
      style={{
        border: `1px solid ${token.colorBorderSecondary}`,
        background: token.colorBgContainer,
        opacity: hidden || lowRelevance || lowQuality || item.readAt ? 0.7 : 1,
      }}
    >
      {item.thumbnailUrl && (
        <a href={item.url} target="_blank" rel="noreferrer" onClick={() => !item.readAt && send({ read: true })} className="relative shrink-0">
          <img src={item.thumbnailUrl} alt="" loading="lazy" className="aspect-video w-full rounded-lg object-cover sm:aspect-auto sm:h-20 sm:w-36" />
          {duration && (
            <span className="absolute bottom-1 right-1 rounded px-1 text-xs tabular-nums" style={{ background: token.colorBgMask, color: token.colorWhite }}>
              {duration}
            </span>
          )}
        </a>
      )}
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <div className="flex min-w-0 items-center gap-2 text-xs" style={{ color: token.colorTextSecondary }}>
          {item.sourceIconUrl && <img src={item.sourceIconUrl} alt="" onError={(e) => (e.currentTarget.style.display = 'none')} className="h-4 w-4 shrink-0 rounded-sm" />}
          <span className="truncate">{item.sourceName ?? t(`radar.plugins.${item.plugin}`, item.plugin)}</span>
          {item.author && item.author !== item.sourceName && <span className="truncate">· {item.author}</span>}
          <span className="shrink-0">· {timeAgo(when, i18n.language)}</span>
        </div>
        <a
          href={item.url}
          target="_blank"
          rel="noreferrer"
          onClick={() => !item.readAt && send({ read: true })}
          className="font-medium"
          style={{ color: token.colorText }}
        >
          {item.title}
        </a>
        {(item.summary ?? item.excerpt) && (
          <Typography.Paragraph type="secondary" ellipsis={{ rows: item.summary ? 3 : 2 }} className="!mb-0 text-sm">
            {item.summary ?? item.excerpt}
          </Typography.Paragraph>
        )}
        <div className="mt-1 flex flex-wrap items-center gap-1">
          {item.mustHave && <Tag color="gold">{t('radar.mustHaveTag')}</Tag>}
          {item.discovery && (
            <Tooltip title={t('radar.discoveryHint')}>
              <Tag color="purple">{t('radar.discoveryTag')}</Tag>
            </Tooltip>
          )}
          {item.relevance != null && (
            <Tooltip title={item.reason}>
              <Tag color={lowRelevance ? 'default' : 'blue'}>{t('radar.relevanceBadge', { value: item.relevance })}</Tag>
            </Tooltip>
          )}
          {item.quality != null && (
            <Tooltip title={item.qualityReason}>
              <Tag color={lowQuality ? 'default' : item.quality >= 70 ? 'green' : 'orange'}>{t('radar.qualityBadge', { value: item.quality })}</Tag>
            </Tooltip>
          )}
          {item.tags.map((tag) => (
            <Tag key={tag} variant="filled">
              {tag}
            </Tag>
          ))}
          {item.extra.isShort && <Tag>{t('radar.shortTag')}</Tag>}
          {item.extra.isLive && <Tag>{t('radar.liveTag')}</Tag>}
          {item.extra.points != null && <Tag>{t('radar.points', { count: item.extra.points })}</Tag>}
          {hidden && <Tag color="default">{t(hidden.key, { word: hidden.word })}</Tag>}
          <span className="ml-auto flex items-center">
            <Tooltip title={t('radar.like')}>
              <Button
                type="text"
                size="small"
                aria-label={t('radar.like')}
                aria-pressed={item.feedback === 'up'}
                icon={item.feedback === 'up' ? <LikeFilled /> : <LikeOutlined />}
                onClick={() => send({ feedback: item.feedback === 'up' ? 'none' : 'up' })}
              />
            </Tooltip>
            <Tooltip title={t('radar.dislike')}>
              <Button
                type="text"
                size="small"
                aria-label={t('radar.dislike')}
                aria-pressed={item.feedback === 'down'}
                icon={item.feedback === 'down' ? <DislikeFilled /> : <DislikeOutlined />}
                onClick={() => send({ feedback: item.feedback === 'down' ? 'none' : 'down' })}
              />
            </Tooltip>
            <Tooltip title={t('radar.saveToNotes')}>
              <Button
                type="text"
                size="small"
                aria-label={t('radar.saveToNotes')}
                loading={toNotes.isPending}
                icon={<FileAddOutlined />}
                onClick={async () => {
                  try {
                    const page = await toNotes.mutateAsync(item.id)
                    message.success(t('radar.savedToNotes', { title: page.title }))
                  } catch (err) {
                    message.error(toErrorMessage(err, t('radar.saveError')))
                  }
                }}
              />
            </Tooltip>
            <Tooltip title={t(item.saved ? 'radar.unsave' : 'radar.save')}>
              <Button
                type="text"
                size="small"
                aria-label={t(item.saved ? 'radar.unsave' : 'radar.save')}
                icon={item.saved ? <StarFilled style={{ color: token.colorWarning }} /> : <StarOutlined />}
                onClick={() => send({ saved: !item.saved })}
              />
            </Tooltip>
          </span>
        </div>
        {others.length > 0 && (
          <Typography.Text type="secondary" className="text-xs">
            {t('radar.alsoIn')}{' '}
            {others.map((o, i) => (
              <span key={o.id}>
                {i > 0 && ', '}
                <a href={o.url} target="_blank" rel="noreferrer">
                  {o.sourceName ?? t(`radar.plugins.${o.plugin}`, o.plugin)}
                </a>
              </span>
            ))}
          </Typography.Text>
        )}
      </div>
    </article>
  )
}
