import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Button, Empty, Segmented, Skeleton, Tabs } from 'antd'
import { PlusOutlined, SettingOutlined, UnorderedListOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { FeedCard } from '../components/FeedCard'
import { groupStories } from '../lib/radar'
import { RadarFormModal } from '../components/RadarFormModal'
import { useFeed, useRadars } from '../hooks/useRadar'

const PAGE = 50
type View = 'all' | 'unread' | 'saved' | 'releases'
/** For you: what passed the radar's thresholds. Everything: also what they hid, to teach the radar with 👍/👎. */
type Scope = 'for-you' | 'everything'

/** The feed (`/radar`, `/radar/:radarId`): every radar or one, newest first; "Everything" adds what the filter hid. */
export function RadarFeedPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { radarId } = useParams()
  const [view, setView] = useState<View>('all')
  const [scope, setScope] = useState<Scope>('for-you')
  const [take, setTake] = useState(PAGE)
  const [creating, setCreating] = useState(false)
  const { data: radars, isLoading: radarsLoading } = useRadars()
  const { data: items = [], isLoading, isFetching } = useFeed({
    radarId,
    unread: view === 'unread' || undefined,
    saved: view === 'saved' || undefined,
    releases: view === 'releases' || undefined,
    showHidden: scope === 'everything' || undefined,
    take,
  })

  if (!radarsLoading && radars?.length === 0)
    return (
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-6">
        <PageHeading title={t('nav.radar')} description={t('radar.subtitle')} />
        <Empty description={t('radar.emptyRadars')}>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            {t('radar.new')}
          </Button>
        </Empty>
        <RadarFormModal open={creating} onClose={() => setCreating(false)} />
      </div>
    )

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-3xl flex-col gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.radar')} description={t('radar.subtitle')} />
        <div className="flex gap-2">
          {radarId && (
            <>
              <Link to={`/radar/${radarId}/sources`}>
                <Button icon={<UnorderedListOutlined />}>{t('radar.sources')}</Button>
              </Link>
              <Link to={`/radar/${radarId}/settings`}>
                <Button icon={<SettingOutlined />} aria-label={t('radar.settings')} />
              </Link>
            </>
          )}
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            {t('radar.new')}
          </Button>
        </div>
      </div>

      <Tabs
        activeKey={radarId ?? 'all'}
        onChange={(key) => navigate(key === 'all' ? '/radar' : `/radar/${key}`)}
        items={[{ key: 'all', label: t('radar.allRadars') }, ...(radars ?? []).map((r) => ({ key: r.id, label: r.name }))]}
      />

      <div className="flex flex-wrap items-center justify-between gap-3">
        <Segmented<View>
          value={view}
          onChange={setView}
          options={[
            { value: 'all', label: t('radar.viewAll') },
            { value: 'unread', label: t('radar.viewUnread') },
            { value: 'saved', label: t('radar.viewSaved') },
            { value: 'releases', label: t('radar.viewReleases') },
          ]}
        />
        <Segmented<Scope>
          value={scope}
          onChange={setScope}
          options={[
            { value: 'for-you', label: t('radar.scopeForYou') },
            { value: 'everything', label: t('radar.scopeEverything') },
          ]}
        />
      </div>

      {isLoading ? (
        <Skeleton active />
      ) : items.length === 0 ? (
        <Empty description={t(radarId ? 'radar.emptyFeed' : 'radar.emptyFeedAll')}>
          {radarId && (
            <Link to={`/radar/${radarId}/sources`}>
              <Button>{t('radar.followSomething')}</Button>
            </Link>
          )}
        </Empty>
      ) : (
        <div className="flex flex-col gap-3">
          {groupStories(items).map(({ item, others }) => (
            <FeedCard key={item.id} item={item} others={others} radar={radars?.find((r) => r.id === item.radarId)} />
          ))}
          {items.length >= take && (
            <Button className="self-center" loading={isFetching} onClick={() => setTake(take + PAGE)}>
              {t('radar.loadMore')}
            </Button>
          )}
        </div>
      )}

      <RadarFormModal open={creating} onClose={() => setCreating(false)} />
    </div>
  )
}
