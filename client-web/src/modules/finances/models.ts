// Finances module types — mirror the backend DTOs/Requests
// (Pottmayer.Pandora.Modules.Finances.Application.Dtos / .Presentation.Requests).
// Backend JSON is camelCase; `DateOnly` dates arrive as "yyyy-MM-dd" and
// `DateTimeOffset` as ISO 8601. `decimal` values arrive as number.

// ---------------------------------------------------------------------------
// Enums (string unions + arrays for UI iteration)
// ---------------------------------------------------------------------------

export const ACCOUNT_TYPES = [
  'cash',
  'checking',
  'savings',
  'international',
  'crypto',
  'investment',
  'benefit',
  'other',
] as const
export type AccountType = (typeof ACCOUNT_TYPES)[number]

/** Which wallet a `benefit` account (meal/food voucher) holds. */
export const BENEFIT_WALLETS = ['food', 'meal', 'flexible'] as const
export type BenefitWallet = (typeof BENEFIT_WALLETS)[number]

export const TRANSACTION_KINDS = [
  'opening-balance',
  'income',
  'expense',
  'transfer-in',
  'transfer-out',
  'investment-contribution',
  'investment-redemption',
  'yield',
  'adjustment',
  'refund',
  'card-statement-payment',
  'statement-writeoff',
] as const
export type TransactionKind = (typeof TRANSACTION_KINDS)[number]

export const TRANSACTION_STATUSES = ['pending', 'posted', 'void'] as const
export type TransactionStatus = (typeof TRANSACTION_STATUSES)[number]

export const TRANSACTION_NATURES = ['income', 'expense'] as const
export type TransactionNature = (typeof TRANSACTION_NATURES)[number]

export const STATEMENT_STATUSES = ['open', 'closed', 'partially-paid', 'paid', 'overdue'] as const
export type StatementStatus = (typeof STATEMENT_STATUSES)[number]

export const TRANSACTION_ORIGINS = ['manual', 'import', 'recurrence', 'projection'] as const
export type TransactionOrigin = (typeof TRANSACTION_ORIGINS)[number]

export const RECURRENCE_FREQUENCIES = ['daily', 'weekly', 'monthly', 'yearly'] as const
export type RecurrenceFrequency = (typeof RECURRENCE_FREQUENCIES)[number]

export const RECURRING_STATUSES = ['active', 'paused', 'finished'] as const
export type RecurringStatus = (typeof RECURRING_STATUSES)[number]

export const PENDING_STATUSES = ['pending', 'approved', 'rejected'] as const
export type PendingStatus = (typeof PENDING_STATUSES)[number]

export const PENDING_SOURCES = ['recurrence', 'import', 'manual'] as const
export type PendingSource = (typeof PENDING_SOURCES)[number]

export const IMPORT_STATUSES = ['received', 'parsing', 'completed', 'failed', 'aborted'] as const
export type ImportStatus = (typeof IMPORT_STATUSES)[number]

export const IMPORT_ROW_STATUSES = ['pending', 'skipped', 'suggestion-created', 'error'] as const
export type ImportRowStatus = (typeof IMPORT_ROW_STATUSES)[number]

export const DEDUP_STATUSES = ['new', 'certain', 'suspected', 'matched'] as const
export type DedupStatus = (typeof DEDUP_STATUSES)[number]

export const TAGGABLE_ENTITY_TYPES = [
  'account',
  'card',
  'card-statement',
  'transaction',
  'recurring-transaction',
  'pending-transaction',
] as const
export type TaggableEntityType = (typeof TAGGABLE_ENTITY_TYPES)[number]

// ---------------------------------------------------------------------------
// Response DTOs
// ---------------------------------------------------------------------------

export interface BankOption {
  code: string
  name: string
}

/** Supported banks (Brazilian COMPE codes). Mirrors the backend Bank registry. */
export const SUPPORTED_BANKS: BankOption[] = [
  { code: '077', name: 'Banco Inter' },
  { code: '085', name: 'Viacredi' },
  { code: '260', name: 'Nubank' },
  { code: '323', name: 'Mercado Pago' },
  { code: '341', name: 'Itaú' },
]

export function bankName(code: string | null | undefined): string | null {
  if (!code) return null
  return SUPPORTED_BANKS.find((b) => b.code === code)?.name ?? code
}

export interface AccountDto {
  id: string
  name: string
  type: AccountType
  currency: string
  institution: string | null
  bankCode: string | null
  benefitWallet: BenefitWallet | null
  description: string | null
  color: string | null
  icon: string | null
  displayOrder: number
  archivedAt: string | null
}

export interface AccountBalanceDto {
  accountId: string
  currency: string
  posted: number
  projected: number
  /** Current value of the account's open investment positions. */
  positionsValue: number
  /** posted + positionsValue. */
  total: number
}

export interface TransactionDto {
  id: string
  accountId: string | null
  cardStatementId: string | null
  cardId: string | null
  /** Which of the card's numbers the purchase was made with, when known. */
  cardNumberId: string | null
  paidStatementId: string | null
  kind: TransactionKind
  status: TransactionStatus
  amount: number
  currency: string
  occurredOn: string
  description: string
  /** Neutral descriptor for system-generated text; null for user-authored descriptions. */
  descriptionKey: string | null
  descriptionArgs: string[] | null
  payee: string | null
  notes: string | null
  systemCategoryId: string | null
  userCategoryId: string | null
  transferGroupId: string | null
  fxRate: number | null
  installmentPlanId: string | null
  installmentNumber: number | null
  origin: TransactionOrigin
  postedAt: string | null
  voidedAt: string | null
  voidReason: string | null
  statementReferenceMonth: string | null
  statementDueDate: string | null
  /** The recurring transaction this entry is the occurrence of, when it is one. */
  recurringTransactionId?: string | null
  attachmentCount: number
}

export type CardNumberKind = 'physical' | 'virtual'

export interface CardNumberDto {
  id: string
  cardId: string
  kind: CardNumberKind
  lastFour: string
  nickname: string | null
  archivedAt: string | null
}

export interface CardNumberRequest {
  kind: CardNumberKind
  lastFour: string
  nickname?: string | null
}

export interface CardDto {
  id: string
  name: string
  brand: string | null
  /** The active physical number's last four (else the first active one's); names the card in lists. */
  lastFour: string | null
  creditLimit: number | null
  closingDay: number
  dueDay: number
  currency: string
  accountId: string
  archivedAt: string | null
  /** Archived ones included, physical first. */
  numbers: CardNumberDto[]
}

export interface CardAvailableLimitDto {
  cardId: string
  creditLimit: number | null
  availableLimit: number | null
}

export interface CardStatementDto {
  id: string
  cardId: string
  referenceMonth: string
  closingDate: string
  dueDate: string
  status: StatementStatus
  totalAmount: number
  paidAmount: number
  remainingAmount: number
  closedAt: string | null
  paidAt: string | null
  overdueAt: string | null
}

export interface CardStatementDetailDto {
  statement: CardStatementDto
  transactions: TransactionDto[]
}

export interface InstallmentItemDto {
  number: number
  transactionId: string
  statementId: string
  referenceMonth: string
  amount: number
  status: TransactionStatus
  statementStatus: StatementStatus
}

export interface InstallmentPlanDto {
  id: string
  cardId: string
  origin: 'manual' | 'import'
  description: string
  installmentCount: number
  totalAmount: number
  totalIsEstimate: boolean
  firstReferenceMonth: string
  remainingAmount: number
  paidInstallments: number
  systemCategoryId: string | null
  userCategoryId: string | null
  installments: InstallmentItemDto[]
}

export interface SystemCategoryDto {
  id: string
  code: string
  name: string
  nature: TransactionNature
  color: string | null
  icon: string | null
  displayOrder: number
  isOther: boolean
  isActive: boolean
  children: SystemCategoryDto[]
}

export interface UserCategoryDto {
  id: string
  name: string
  nature: TransactionNature
  parentCategoryId: string | null
  color: string | null
  icon: string | null
  displayOrder: number
  isActive: boolean
  children: UserCategoryDto[]
}

export interface TagDto {
  id: string
  name: string
  color: string | null
}

/** What a collection's transactions in one currency add up to, counted like the charts. */
export interface CollectionTotalDto {
  currency: string
  spent: number
  earned: number
  balance: number
  /** The spending per top-level category, largest first. */
  categories: CategoryAmountDto[]
}

/** A box of transactions (a trip, a renovation). */
export interface CollectionDto {
  id: string
  name: string
  color: string | null
  transactionCount: number
  totals: CollectionTotalDto[]
}

export interface TagLinkDto {
  id: string
  tagId: string
  entityType: TaggableEntityType
  entityId: string
}

export interface AuditEventDto {
  id: string
  actorUserId: string | null
  entityType: string
  entityId: string
  eventType: string
  data: string | null
  correlationId: string | null
  occurredAt: string
}

export interface RecurringTransactionDto {
  id: string
  name: string
  accountId: string | null
  cardId: string | null
  kind: TransactionKind
  amount: number | null
  amountIsEstimate: boolean
  description: string
  payee: string | null
  systemCategoryId: string | null
  userCategoryId: string | null
  frequency: RecurrenceFrequency
  interval: number
  dayOfMonth: number | null
  weekday: number | null
  startDate: string
  endDate: string | null
  maxOccurrences: number | null
  status: RecurringStatus
  autoPost: boolean
  autoGenerate: boolean
  nextOccurrenceOn: string
  occurrencesCount: number
  createdAt: string
  updatedAt: string | null
}

export interface PendingTransactionDto {
  id: string
  source: PendingSource
  recurringTransactionId: string | null
  accountId: string | null
  cardId: string | null
  kind: TransactionKind
  amount: number | null
  currency: string
  occurredOn: string
  description: string
  payee: string | null
  notes: string | null
  systemCategoryId: string | null
  userCategoryId: string | null
  suggestedStatementId: string | null
  /** Immutable JSON snapshot of the originally generated proposal. */
  originalPayload: string
  status: PendingStatus
  decidedAt: string | null
  decidedBy: string | null
  rejectionReason: string | null
  transactionId: string | null
  /** Import provenance / dedup — null for recurrence-sourced suggestions. */
  importRowId: string | null
  dedupStatus: DedupStatus | null
  duplicateOfTransactionId: string | null
  /** Another suggestion this one may repeat (a receipt read by AI, then the same line imported). */
  duplicateOfPendingId: string | null
  createdAt: string
  updatedAt: string | null
  attachmentCount: number
}

export type AttachmentKind = 'bill' | 'receipt' | 'invoice' | 'other'

/**
 * Where a file is attached — one transaction, inbox suggestion or card statement — or the queue of files
 * shared with the assistant bot, waiting to be filed under one of them.
 */
export type AttachmentOwner =
  | { transactionId: string }
  | { pendingTransactionId: string }
  | { cardStatementId: string }
  | { queued: true }

export interface AttachmentDto {
  id: string
  transactionId: string | null
  pendingTransactionId: string | null
  cardStatementId: string | null
  kind: AttachmentKind
  /** The library file attached; removing the attachment leaves it in the library. */
  libraryFileId: string
  fileName: string
  contentType: string
  sizeBytes: number
  /** What the user wrote with the file when they shared it with the bot. */
  note: string | null
  /** Authenticated path of the bytes; fetch it through the API client (see `openAttachment`). */
  url: string
  createdAt: string
}

// ---------------------------------------------------------------------------
// Requests (create/update payloads)
// ---------------------------------------------------------------------------

export interface CreateAccountRequest {
  name: string
  type: AccountType
  currency: string
  institution?: string | null
  bankCode?: string | null
  description?: string | null
  color?: string | null
  icon?: string | null
  displayOrder: number
  openingBalance?: number | null
  benefitWallet?: BenefitWallet | null
}

export interface UpdateAccountRequest {
  name: string
  type: AccountType
  institution?: string | null
  bankCode?: string | null
  benefitWallet?: BenefitWallet | null
  description?: string | null
  color?: string | null
  icon?: string | null
  displayOrder: number
}

export interface CreateCardRequest {
  name: string
  brand?: string | null
  creditLimit?: number | null
  closingDay: number
  dueDay: number
  currency: string
  accountId: string
}

export interface UpdateCardRequest {
  name: string
  brand?: string | null
  creditLimit?: number | null
  closingDay: number
  dueDay: number
  accountId: string
}

export interface CreateTransactionRequest {
  accountId?: string | null
  cardId?: string | null
  cardStatementId?: string | null
  kind: TransactionKind
  amount: number
  occurredOn: string
  description: string
  payee?: string | null
  notes?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
  installments?: number
  cardNumberId?: string | null
  /** Collections it goes into; every installment goes. */
  collectionIds?: string[]
}

export interface CreateTransferRequest {
  fromAccountId: string
  toAccountId: string
  amountOut: number
  amountIn?: number | null
  fxRate?: number | null
  occurredOn: string
  description: string
  notes?: string | null
}

export interface UpdateTransactionRequest {
  description: string
  payee?: string | null
  notes?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
  /** Always send the current value: leaving it out clears the link. */
  cardNumberId?: string | null
}

export interface VoidTransactionRequest {
  reason?: string | null
  voidEntirePlan?: boolean
}

export interface PayStatementRequest {
  accountId: string
  amount: number
  occurredOn?: string | null
  description?: string | null
  notes?: string | null
  fxRate?: number | null
}

export interface CreateUserCategoryRequest {
  name: string
  nature: TransactionNature
  parentCategoryId?: string | null
  color?: string | null
  icon?: string | null
  displayOrder: number
}

export interface UpdateUserCategoryRequest {
  name: string
  color?: string | null
  icon?: string | null
  displayOrder: number
}

export interface CreateTagRequest {
  name: string
  color?: string | null
}

/** The body that creates or changes a collection. */
export interface CollectionRequest {
  name: string
  color?: string | null
}

export interface UpdateTagRequest {
  name: string
  color?: string | null
}

export interface LinkTagRequest {
  entityType: TaggableEntityType
  entityId: string
}

export interface SetEntityTagsRequest {
  tagIds: string[]
}

export interface CreateRecurringTransactionRequest {
  name: string
  accountId?: string | null
  cardId?: string | null
  kind: TransactionKind
  amount?: number | null
  amountIsEstimate: boolean
  description: string
  payee?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
  frequency: RecurrenceFrequency
  interval: number
  dayOfMonth?: number | null
  weekday?: number | null
  startDate: string
  endDate?: string | null
  maxOccurrences?: number | null
  autoPost: boolean
  autoGenerate: boolean
}

export interface UpdateRecurringTransactionRequest {
  name: string
  amount?: number | null
  amountIsEstimate: boolean
  description: string
  payee?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
  endDate?: string | null
  maxOccurrences?: number | null
  autoPost: boolean
  autoGenerate: boolean
}

export interface GenerateRecurringTransactionOccurrenceRequest {
  destination: 'inbox' | 'transactions'
  advanceSchedule: boolean
  occurredOn?: string | null
  amount?: number | null
  description?: string | null
  payee?: string | null
  notes?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
}

export interface GeneratedOccurrenceDto {
  destination: 'inbox' | 'transactions'
  pending: PendingTransactionDto | null
  transaction: TransactionDto | null
}

export interface UpdatePendingTransactionRequest {
  kind: TransactionKind
  amount?: number | null
  occurredOn: string
  description: string
  payee?: string | null
  notes?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
  suggestedStatementId?: string | null
  /** Sets the target of a manual suggestion that has none yet (at most one of the two). */
  accountId?: string | null
  cardId?: string | null
}

export interface RejectPendingTransactionRequest {
  reason?: string | null
}

export interface ApprovePendingTransactionBatchRequest {
  ids: string[]
}

/** Links an import suggestion to a transaction the user already has (no new transaction is created). */
export interface LinkPendingTransactionRequest {
  transactionId: string
}

/** Turns two account suggestions (one outflow, one inflow) into a transfer pair. */
export interface CreateTransferFromPendingRequest {
  outflowPendingId: string
  inflowPendingId: string
  description?: string | null
  occurredOn?: string | null
}

/** Filters for the pending transaction inbox (GET /pending-transactions). */
export interface PendingTransactionFilters {
  source?: PendingSource
  accountId?: string
  cardId?: string
  from?: string
  to?: string
  skip?: number
  take?: number
}

// ---------------------------------------------------------------------------
// Import DTOs (phases 09 / 10)
// ---------------------------------------------------------------------------

export interface ImportLayoutDto {
  id: string
  layoutCode: string
  name: string
  bankName: string | null
  bankCode: string | null
  fileFormat: string
  accountType: string
  isSystemLayout: boolean
  createdAt: string
}

export interface ImportFileDto {
  id: string
  userId: string
  layoutId: string | null
  accountId: string | null
  cardId: string | null
  fileName: string
  fileHash: string
  fileSize: number
  correlationId: string
  cutoffDate: string | null
  status: ImportStatus
  totalRows: number
  parsedRows: number
  errorRows: number
  duplicateRows: number
  suggestionRows: number
  retryCount: number
  errorMessage: string | null
  startedAt: string | null
  completedAt: string | null
  createdAt: string
}

export interface ImportRowDto {
  id: string
  importFileId: string
  rowIndex: number
  rawData: string
  parsedPayload: string | null
  externalId: string | null
  dedupKey: string | null
  dedupStatus: DedupStatus
  matchedTransactionId: string | null
  matchedPendingTransactionId: string | null
  installmentNumber: number | null
  installmentCount: number | null
  matchedInstallmentPlanId: string | null
  pendingTransactionId: string | null
  status: ImportRowStatus
  errorMessage: string | null
  createdAt: string
}

export interface ImportFileFilters {
  skip?: number
  take?: number
}

/** Filters for the transaction list (GET /transactions and /accounts/{id}/transactions). */
export interface TransactionFilters {
  accountId?: string
  from?: string
  to?: string
  kind?: TransactionKind
  status?: TransactionStatus
  systemCategoryId?: string
  userCategoryId?: string
  text?: string
  origin?: TransactionOrigin
  tags?: string[]
  collections?: string[]
  skip?: number
  take?: number
}

// ---------------------------------------------------------------------------
// Investments (part 1: the portfolio core)
// ---------------------------------------------------------------------------

/** `unit`: quantity and average cost. `application`: fixed income, one position per application. */
export const ASSET_BEHAVIORS = ['unit', 'application'] as const
export type AssetBehavior = (typeof ASSET_BEHAVIORS)[number]

export const POSITION_MOVEMENT_KINDS = [
  'opening', 'buy', 'sell', 'redemption', 'maturity', 'income', 'split', 'come-cotas',
] as const
export type PositionMovementKind = (typeof POSITION_MOVEMENT_KINDS)[number]

export const FIXED_INCOME_INDEXES = ['cdi', 'selic', 'ipca', 'pre', 'other'] as const
export type FixedIncomeIndex = (typeof FIXED_INCOME_INDEXES)[number]

export const INCOME_KINDS = ['dividend', 'interest-on-equity', 'rent', 'coupon', 'other'] as const
export type IncomeKind = (typeof INCOME_KINDS)[number]

export interface AssetClassDto {
  id: string
  /** Set on system classes; the UI translates them by code. */
  code: string | null
  name: string
  behavior: AssetBehavior
  isSystem: boolean
  archivedAt: string | null
}

export interface AssetDto {
  id: string
  assetClassId: string
  name: string
  code: string | null
  isin: string | null
  issuer: string | null
  currency: string
  archivedAt: string | null
  /** Where its price comes from; null when its values are reported by hand. */
  quoteSource: QuoteSource | null
  quoteSymbol: string | null
}

export type QuoteSource = 'brapi' | 'coingecko' | 'ptax'

/** Where a value came from: reported by hand, imported, a market quote, or the index curve (gross of taxes). */
export type ValuationSource = 'manual' | 'import' | 'quote' | 'curve'

export interface PositionDto {
  id: string
  accountId: string
  assetId: string
  assetName: string
  assetCode: string | null
  assetClassId: string
  behavior: AssetBehavior
  status: 'open' | 'closed'
  currency: string
  quantity: number | null
  averageCost: number | null
  investedAmount: number | null
  appliedOn: string | null
  index: FixedIncomeIndex | null
  indexPercent: number | null
  spreadRate: number | null
  maturityOn: string | null
  costBasis: number
  /** Latest reported value, or the cost when none was reported (valuedOn null). */
  currentValue: number
  valuedOn: string | null
  closedAt: string | null
  valuationSource: ValuationSource | null
}

export interface PositionMovementDto {
  id: string
  kind: PositionMovementKind
  occurredOn: string
  quantity: number | null
  unitPrice: number | null
  grossAmount: number | null
  costs: number
  taxWithheld: number
  netAmount: number | null
  incomeKind: IncomeKind | null
  splitFactor: number | null
  realizedResult: number | null
  transactionId: string | null
  notes: string | null
  createdAt: string
}

export interface PositionValuationDto {
  id: string
  positionId: string
  valuedOn: string
  value: number
  source: ValuationSource
}

export interface PositionDetailDto {
  position: PositionDto
  movements: PositionMovementDto[]
  valuations: PositionValuationDto[]
}

export interface InvestmentGroupDto {
  /** The asset class or the account. */
  id: string
  currency: string
  value: number
}

export interface InvestmentsSummaryDto {
  totals: { currency: string; value: number; cost: number }[]
  byClass: InvestmentGroupDto[]
  byAccount: InvestmentGroupDto[]
  upcomingMaturities: PositionDto[]
}

export interface CreateAssetRequest {
  assetClassId: string
  name: string
  code?: string | null
  isin?: string | null
  issuer?: string | null
  currency: string
  /** Omitted takes the class default; 'none' reports values by hand. */
  quoteSource?: QuoteSource | 'none'
  quoteSymbol?: string | null
}

export interface CreatePositionRequest {
  accountId: string
  assetId: string
  kind: 'opening' | 'buy'
  occurredOn: string
  quantity?: number | null
  unitPrice?: number | null
  averageCost?: number | null
  investedAmount?: number | null
  currentValue?: number | null
  costs?: number
  index?: FixedIncomeIndex | null
  indexPercent?: number | null
  spreadRate?: number | null
  maturityOn?: string | null
  notes?: string | null
}

export interface AddPositionMovementRequest {
  kind: PositionMovementKind
  occurredOn: string
  quantity?: number | null
  unitPrice?: number | null
  grossAmount?: number | null
  costs?: number
  taxWithheld?: number
  incomeKind?: IncomeKind | null
  splitFactor?: number | null
  notes?: string | null
}


// ── Charts (analytics) ──────────────────────────────────────────────────────

/** What a chart sums: one currency, optionally narrowed to some accounts, cards and categories. */
export interface AnalyticsFilter {
  currency: string
  accountIds?: string[]
  cardIds?: string[]
  categoryIds?: string[]
}

/** Spending in one category; `categoryId` null is "no category". A subcategory sums into its parent. */
export interface CategoryAmountDto {
  categoryId: string | null
  amount: number
  hasChildren: boolean
}

/** One month (`yyyy-MM`): income and spending (purchases minus refunds). */
export interface CashFlowMonthDto {
  month: string
  income: number
  expense: number
}

export interface CategoryTrendDto {
  months: { month: string; amount: number }[]
  average: number
}

/** Spending accumulated day by day: index 0 is day 1. */
export interface SpendingPaceDto {
  current: number[]
  previous: number[]
}

/** How the user wants one chart card drawn; absent parts fall back to the card's defaults. */
export interface ChartViewDto {
  cardKey: string
  view: string | null
  collapsed: boolean | null
}

/** What was spent on a tag in a period. A purchase with two tags counts in both. */
export interface TagAmountDto {
  tagId: string
  amount: number
}

/** One of the largest purchases in a period. */
export interface TopExpenseDto {
  id: string
  occurredOn: string
  description: string
  amount: number
  categoryId: string | null
  accountId: string | null
  cardId: string | null
}

/** Each account's posted balance at the end of each month; `balances` line up with `months` (`yyyy-MM`). */
export interface AccountBalancesDto {
  months: string[]
  accounts: { accountId: string; balances: number[] }[]
}

/** A statement's total in its reference month (`yyyy-MM`). */
export interface StatementTotalDto {
  statementId: string
  cardId: string
  referenceMonth: string
  amount: number
  status: string
}

/** The month's recurring purchases: expected from the templates, and what was already posted. */
export interface RecurringProgressDto {
  committed: number
  posted: number
  items: { id: string; name: string; expected: number; posted: number; isEstimate: boolean }[]
}

/** The overview's numbers in one currency. */
export interface FinanceKpisDto {
  netWorth: number
  spent: number
  spentPrevious: number
  earned: number
  nextStatement: { statementId: string; cardId: string; amount: number; dueDate: string } | null
}

/** At the end of a month (`yyyy-MM`): the accounts' posted balance and the investments' value. */
export interface NetWorthMonthDto {
  month: string
  accounts: number
  investments: number
}

/** What moved through the portfolio in a month (`yyyy-MM`), as cash, net of tax and costs. */
export interface InvestmentFlowMonthDto {
  month: string
  contributed: number
  redeemed: number
  income: number
}

/** Something still expected in the month; `amount` is signed (money in is positive) and null when not known yet. */
export interface ForecastItemDto {
  date: string
  source: 'scheduled' | 'recurring' | 'statement'
  id: string
  name: string
  amount: number | null
  isEstimate: boolean
}

/** The accounts' balance in a month: realized up to today, projected after it (today has both). */
export interface MonthForecastDto {
  today: number
  end: number
  days: { day: string; realized: number | null; projected: number | null }[]
  items: ForecastItemDto[]
}

/** One budgeted category in a month (see docs/modules/finances/pt-BR/budgets.md). */
export interface BudgetStatusDto {
  categoryId: string
  parentCategoryId: string | null
  startsOn: string
  amount: number
  spent: number
  /** Where spending would be today at an even pace. */
  expected: number
}

/** The month's budgets: the total (a child whose parent has a budget is left out of it) and each category. */
export interface BudgetsDto {
  amount: number
  spent: number
  expected: number
  items: BudgetStatusDto[]
}

/** Fields applied to every selected inbox suggestion; omitted ones are left as they are. */
export interface BulkUpdatePendingTransactionsRequest {
  ids: string[]
  description?: string | null
  payee?: string | null
  notes?: string | null
  systemCategoryId?: string | null
  userCategoryId?: string | null
}

/** What linking a transaction to a recurrence settled besides marking it. */
export interface LinkTransactionToRecurrenceResult {
  transaction: TransactionDto
  /** The open suggestion of that period it resolved. */
  resolvedPendingId: string | null
  /** The scheduled date it took the place of. */
  skippedOccurrenceOn: string | null
}

/** The decimal and long fields of this module's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set([
  'accounts', 'amount', 'availableLimit', 'average', 'averageCost', 'balance', 'balances', 'committed', 'contributed',
  'cost', 'costBasis', 'costs', 'creditLimit', 'current', 'currentValue', 'earned', 'end',
  'expected', 'expense', 'fxRate', 'grossAmount', 'income', 'indexPercent', 'investedAmount', 'investments',
  'netAmount', 'netWorth', 'paidAmount', 'positionsValue', 'posted', 'previous', 'projected', 'quantity',
  'realized', 'realizedResult', 'redeemed', 'remainingAmount', 'sizeBytes', 'spent', 'spentPrevious', 'splitFactor',
  'spreadRate', 'taxWithheld', 'today', 'total', 'totalAmount', 'unitPrice', 'value',
])
