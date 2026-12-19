import { useTranslation } from 'react-i18next'
import { formatReferenceMonth } from '@/modules/finances/lib/format'

/** "Mar 2020 – present" for a period; an open end is the present. */
export function usePeriodLabel() {
  const { t } = useTranslation()
  return (start: string | null, end: string | null) =>
    start ? `${formatReferenceMonth(start)} – ${end ? formatReferenceMonth(end) : t('career.present')}` : end ? formatReferenceMonth(end) : ''
}
