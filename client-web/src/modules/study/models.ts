export type Rating = 'again' | 'hard' | 'good' | 'easy'
export const RATINGS: Rating[] = ['again', 'hard', 'good', 'easy']

export type CardKind = 'basic' | 'multiple-choice' | 'short-answer' | 'explain'
export const CARD_KINDS: CardKind[] = ['basic', 'multiple-choice', 'short-answer', 'explain']

/** A draft was proposed by the AI and waits to be accepted; it is never reviewed. */
export type CardStatus = 'draft' | 'active' | 'suspended' | 'archived'

export interface BasicContent { front: string; back: string }
export interface MultipleChoiceContent { question: string; options: string[]; correct: number[]; explanation?: string }
export interface ShortAnswerContent { question: string; answer: string; accept?: string[] }
export interface ExplainContent { prompt: string; keyPoints: string[] }
export type CardContent = BasicContent | MultipleChoiceContent | ShortAnswerContent | ExplainContent

export interface TopicDto {
  id: string
  name: string
  description: string | null
  icon: string | null
  color: string | null
  schedulerKey: string
  newCardsPerDay: number
  reviewsPerDay: number
  archivedAt: string | null
  createdAt: string
  /** Active cards. */
  cards: number
  /** Seen cards due by the end of the day. */
  due: number
  /** Never reviewed. */
  new: number
  /** Cards whose interval reached 21 days. */
  mastered: number
  /** The parent topic in the tree; null at the top. */
  parentId: string | null
}

/** A topic the AI proposes; nothing exists until the user creates it. */
export interface TopicSuggestionDto { name: string; description: string | null; reason: string }

export interface SourcePageDto {
  pageId: string
  title: string
  version: number
  /** The version cards were last generated from or that was marked as seen; null when never. */
  versionSeen: number | null
  /** Edited since then. */
  changed: boolean
}

export interface TopicSourceDto {
  id: string
  kind: 'folder' | 'page'
  notesId: string
  includeChildren: boolean
  /** False when the folder or page is gone or Notes can no longer be read. */
  available: boolean
  name: string | null
  pages: SourcePageDto[]
}

export interface CardDto {
  id: string
  topicId: string
  kind: CardKind
  graderKey: string | null
  /** The grader in effect. */
  grader: string
  content: CardContent
  status: CardStatus
  sourcePageId: string | null
  dueAt: string | null
  reps: number
  lapses: number
  lastReviewedAt: string | null
  createdAt: string
  updatedAt: string
}

/** What a card shows before the answer: front, question (+ options, multiple) or prompt. */
export interface CardPrompt {
  front?: string
  question?: string
  options?: string[]
  multiple?: boolean
  prompt?: string
}

export interface TodayCardDto {
  cardId: string
  topicId: string
  kind: CardKind
  grader: string
  prompt: CardPrompt
  isNew: boolean
  dueAt: string
}

export interface TodayTopicDto { topicId: string; name: string; icon: string | null; color: string | null; due: number; new: number }

export interface TodayDto {
  cards: TodayCardDto[]
  topics: TodayTopicDto[]
  moreDue: number
  moreNew: number
  reviewedToday: number
  streak: number
}

export interface CheckAnswerDto {
  grader: string
  suggestedRating: Rating | null
  feedback: string | null
  content: CardContent
  /** The grader could not answer (the Assistant is off or failed): the user rates alone. */
  graderFailed: boolean
  sourcePageId: string | null
}

/** The card's Notes page and the text of the blocks it comes from (none for a card written by hand). */
export interface CardSourceDto { pageId: string; title: string; blocks: string[] }

export interface AnswerDto { reviewId: string; dueAt: string; reps: number; lapses: number }

export interface TopicRequest {
  name: string
  description: string | null
  icon: string | null
  color: string | null
  newCardsPerDay: number
  reviewsPerDay: number
  schedulerKey: string
  parentId: string | null
}

export interface CardRequest { content: CardContent; graderKey: string | null; sourcePageId: string | null }

export interface CatalogDto { schedulers: string[]; kinds: { key: CardKind; defaultGrader: string }[]; graders: string[] }

export interface GenerateCardsDto {
  drafts: CardDto[]
  /** Cards the AI wrote that did not fit their kind. */
  invalid: number
  /** Cards that repeated a question of the topic. */
  repeated: number
  parts: number
}

export interface StudySettingsDto {
  reminderEnabled: boolean
  /** Local time, "HH:mm". */
  reminderTime: string
  defaultNewCardsPerDay: number
  defaultReviewsPerDay: number
}
