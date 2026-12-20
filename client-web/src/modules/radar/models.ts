// Mirrors of the Radar DTOs and requests (docs/modules/radar/en/README.md).

export const DELIVERIES = ['now', 'digest', 'feed'] as const
export type Delivery = (typeof DELIVERIES)[number]

export type SourceStatus = 'active' | 'paused' | 'failing'
export type ItemStatus = 'new' | 'filtered' | 'scored' | 'failed'
export type Feedback = 'up' | 'down'

export interface PluginField {
  key: string
  labelKey: string
  type: 'text' | 'number' | 'select'
  required: boolean
  options: string[] | null
  default: string | null
}

export interface PluginDto {
  key: string
  output: string
  canFollow: boolean
  canSearch: boolean
  fields: PluginField[]
}

export interface RadarDto {
  id: string
  name: string
  icon: string | null
  color: string | null
  position: number
  interestProfile: string | null
  mustHave: string[]
  blocked: string[]
  minRelevance: number
  minQuality: number
  groupStories: boolean
  briefing: boolean
  digestFrequency: 'daily' | 'weekly' | 'off'
  digestTime: string
  digestWeekday: number
  digestMaxItems: number
  discoveryShare: number
  createdAt: string
}

/** What is left out takes the new radar's default. */
export type RadarRequest = Partial<Omit<RadarDto, 'id' | 'position' | 'createdAt'>> & { name: string }

export interface SourceFilters {
  noShorts: boolean
  noLives: boolean
  minDurationSeconds: number | null
  maxDurationSeconds: number | null
  languages: string[] | null
}

export interface SourceDto {
  id: string
  radarId: string
  plugin: string
  name: string
  iconUrl: string | null
  config: Record<string, string>
  filters: SourceFilters
  delivery: Delivery
  intervalMinutes: number
  status: SourceStatus
  lastFetchedAt: string | null
  lastError: string | null
  failureCount: number
  createdAt: string
}

export interface ResolvedSourceDto {
  plugin: string
  config: Record<string, string>
  name: string
  iconUrl: string | null
}

export interface FollowSourceRequest {
  radarId: string
  plugin: string
  values: Record<string, string>
  filters?: Partial<SourceFilters>
  delivery: Delivery
  intervalMinutes: number
}

export interface UpdateSourceRequest {
  radarId: string
  name: string
  filters: SourceFilters
  delivery: Delivery
  intervalMinutes: number
  paused: boolean
}

export interface ItemExtra {
  durationSeconds: number | null
  isShort: boolean
  isLive: boolean
  points: number | null
  comments: number | null
  memberOnly: boolean
  language: string | null
}

export interface FeedItemDto {
  id: string
  radarId: string
  itemId: string
  sourceId: string | null
  sourceName: string | null
  sourceIconUrl: string | null
  plugin: string
  url: string
  title: string
  author: string | null
  publishedAt: string | null
  excerpt: string | null
  thumbnailUrl: string | null
  extra: ItemExtra
  status: ItemStatus
  filterReason: string | null
  relevance: number | null
  quality: number | null
  summary: string | null
  reason: string | null
  qualityReason: string | null
  tags: string[]
  mustHave: boolean
  discovery: boolean
  feedback: Feedback | null
  saved: boolean
  readAt: string | null
  createdAt: string
  topicId: string | null
  /** Items of the same news share it (R4): the feed shows them as one card. */
  storyId: string | null
}

export interface TopicDto {
  id: string
  radarId: string
  query: string
  language: string | null
  plugins: string[]
  filters: SourceFilters
  delivery: Delivery
  intervalMinutes: number
  status: SourceStatus
  lastFetchedAt: string | null
  lastError: string | null
  failureCount: number
  createdAt: string
}

export interface TopicRequest {
  radarId: string
  query: string
  language: string | null
  plugins: string[]
  delivery: Delivery
  intervalMinutes: number
  paused?: boolean
}

export interface FeedQuery {
  radarId?: string
  sourceId?: string
  unread?: boolean
  saved?: boolean
  showHidden?: boolean
  /** R5: only `github-releases` items and items tagged `release`. */
  releases?: boolean
  skip?: number
  take?: number
}

export interface MarkItemRequest {
  feedback?: Feedback | 'none'
  saved?: boolean
  read?: boolean
}

export interface ImportResultDto {
  followed: number
  alreadyFollowed: number
}

export const YOUTUBE_SCOPE = 'https://www.googleapis.com/auth/youtube.readonly'
