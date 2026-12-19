import { useTranslation } from 'react-i18next'
import { Button, Input, Select, Tooltip } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import type { AchievementDto, DocumentContent, DocumentItem, DocumentSection } from '../models'

type Edit = (change: (draft: DocumentContent) => void) => void

/** Moves one entry of a list up (-1) or down (+1); outside the list it does nothing. */
function move<T>(list: T[], index: number, by: -1 | 1) {
  const to = index + by
  if (to < 0 || to >= list.length) return
  ;[list[index], list[to]] = [list[to], list[index]]
}

function Order({ label, onUp, onDown, onRemove }: { label: string; onUp: () => void; onDown: () => void; onRemove: () => void }) {
  const { t } = useTranslation()
  return (
    <span className="flex shrink-0">
      <Tooltip title={t('career.documents.moveUp')}><Button type="text" size="small" icon={<ArrowUpOutlined />} onClick={onUp} aria-label={`${t('career.documents.moveUp')}: ${label}`} /></Tooltip>
      <Tooltip title={t('career.documents.moveDown')}><Button type="text" size="small" icon={<ArrowDownOutlined />} onClick={onDown} aria-label={`${t('career.documents.moveDown')}: ${label}`} /></Tooltip>
      <Tooltip title={t('common.delete')}><Button type="text" size="small" danger icon={<DeleteOutlined />} onClick={onRemove} aria-label={`${t('common.delete')}: ${label}`} /></Tooltip>
    </span>
  )
}

const box = 'flex flex-col gap-2 rounded-md border p-3'
const boxStyle = { borderColor: 'var(--ant-color-border-secondary)' }

/**
 * The document as a list of sections (spec §9.2): header, summary, then each section with its items. Every text is a
 * copy, so editing a bullet never changes the achievement it came from.
 */
export function DocumentSectionsEditor({ content, edit, achievements }: { content: DocumentContent; edit: Edit; achievements: AchievementDto[] }) {
  const { t } = useTranslation()

  const item = (si: number, s: DocumentSection, ii: number, it: DocumentItem) => {
    const label = it.title || t('career.documents.untitled')
    const at = (d: DocumentContent) => d.sections[si].items![ii]
    const offered = achievements.filter((a) => (!it.positionId || a.positionId === it.positionId) && !it.bullets?.some((b) => b.achievementId === a.id))
    return (
      <div key={ii} className={box} style={boxStyle}>
        <div className="flex items-start gap-2">
          <div className="grid flex-1 grid-cols-1 gap-2 sm:grid-cols-3">
            <Input value={it.title ?? ''} placeholder={t('career.documents.itemTitle')} aria-label={t('career.documents.itemTitle')}
              onChange={(e) => edit((d) => { at(d).title = e.target.value })} />
            <Input value={(s.kind === 'education' ? it.institution : it.company) ?? ''} placeholder={t(s.kind === 'education' ? 'career.documents.institution' : 'career.documents.company')}
              aria-label={t(s.kind === 'education' ? 'career.documents.institution' : 'career.documents.company')}
              onChange={(e) => edit((d) => { if (s.kind === 'education') at(d).institution = e.target.value; else at(d).company = e.target.value })} />
            <Input value={it.period ?? ''} placeholder={t('career.documents.period')} aria-label={t('career.documents.period')}
              onChange={(e) => edit((d) => { at(d).period = e.target.value })} />
          </div>
          <Order label={label} onUp={() => edit((d) => move(d.sections[si].items!, ii, -1))} onDown={() => edit((d) => move(d.sections[si].items!, ii, 1))}
            onRemove={() => edit((d) => { d.sections[si].items!.splice(ii, 1) })} />
        </div>
        {s.kind === 'experience' && (
          <>
            {(it.bullets ?? []).map((b, bi) => (
              <div key={bi} className="flex items-start gap-2 pl-3">
                <Input.TextArea value={b.text} autoSize={{ minRows: 1, maxRows: 4 }} maxLength={2000} aria-label={t('career.documents.bullet')}
                  onChange={(e) => edit((d) => { at(d).bullets![bi].text = e.target.value })} />
                <Order label={b.text.slice(0, 40)} onUp={() => edit((d) => move(at(d).bullets!, bi, -1))} onDown={() => edit((d) => move(at(d).bullets!, bi, 1))}
                  onRemove={() => edit((d) => { at(d).bullets!.splice(bi, 1) })} />
              </div>
            ))}
            <div className="flex flex-wrap gap-2 pl-3">
              <Select className="min-w-64 flex-1" showSearch={{ optionFilterProp: 'label' }} value={null} placeholder={t('career.documents.addAchievement')}
                aria-label={t('career.documents.addAchievement')} disabled={offered.length === 0}
                options={offered.map((a) => ({ value: a.id, label: a.text }))}
                onChange={(id: string) => edit((d) => { (at(d).bullets ??= []).push({ achievementId: id, text: achievements.find((a) => a.id === id)!.text }) })} />
              <Button icon={<PlusOutlined />} onClick={() => edit((d) => { (at(d).bullets ??= []).push({ achievementId: null, text: '' }) })}>
                {t('career.documents.addLine')}
              </Button>
            </div>
          </>
        )}
      </div>
    )
  }

  const section = (s: DocumentSection, si: number) => {
    const name = s.kind === 'text' ? s.title || t('career.documents.sections.text') : t(`career.documents.sections.${s.kind}`)
    return (
      <section key={si} className={box} style={boxStyle} aria-label={name}>
        <div className="flex items-center gap-2">
          <strong className="flex-1">{name}</strong>
          <Order label={name} onUp={() => edit((d) => move(d.sections, si, -1))} onDown={() => edit((d) => move(d.sections, si, 1))}
            onRemove={() => edit((d) => { d.sections.splice(si, 1) })} />
        </div>
        {s.kind === 'text' && (
          <>
            <Input value={s.title ?? ''} placeholder={t('career.documents.sectionTitle')} aria-label={t('career.documents.sectionTitle')}
              onChange={(e) => edit((d) => { d.sections[si].title = e.target.value })} />
            <Input.TextArea value={s.body ?? ''} autoSize={{ minRows: 2, maxRows: 8 }} aria-label={t('career.documents.sectionBody')}
              onChange={(e) => edit((d) => { d.sections[si].body = e.target.value })} />
          </>
        )}
        {s.kind === 'skills' && (
          <>
            {(s.groups ?? []).map((g, gi) => (
              <div key={gi} className="flex items-start gap-2">
                <Input className="w-40 shrink-0" value={g.label} aria-label={t('career.documents.groupLabel')}
                  onChange={(e) => edit((d) => { d.sections[si].groups![gi].label = e.target.value })} />
                <Select mode="tags" className="flex-1" value={g.items} aria-label={t('career.documents.groupItems')}
                  onChange={(items: string[]) => edit((d) => { d.sections[si].groups![gi].items = items })} />
                <Order label={g.label} onUp={() => edit((d) => move(d.sections[si].groups!, gi, -1))} onDown={() => edit((d) => move(d.sections[si].groups!, gi, 1))}
                  onRemove={() => edit((d) => { d.sections[si].groups!.splice(gi, 1) })} />
              </div>
            ))}
            <Button className="self-start" icon={<PlusOutlined />} onClick={() => edit((d) => { (d.sections[si].groups ??= []).push({ label: '', items: [] }) })}>
              {t('career.documents.addGroup')}
            </Button>
          </>
        )}
        {(s.kind === 'experience' || s.kind === 'education') && (
          <>
            {(s.items ?? []).map((it, ii) => item(si, s, ii, it))}
            <Button className="self-start" icon={<PlusOutlined />} onClick={() => edit((d) => { (d.sections[si].items ??= []).push({ title: '', bullets: [] }) })}>
              {t('career.documents.addItem')}
            </Button>
          </>
        )}
      </section>
    )
  }

  return (
    <div className="flex flex-col gap-3">
      <section className={box} style={boxStyle} aria-label={t('career.documents.header')}>
        <strong>{t('career.documents.header')}</strong>
        <Input value={content.header?.fullName ?? ''} placeholder={t('career.profile.fullName')} aria-label={t('career.profile.fullName')}
          onChange={(e) => edit((d) => { (d.header ??= {}).fullName = e.target.value })} />
        <Input value={content.header?.headline ?? ''} placeholder={t('career.profile.headline')} aria-label={t('career.profile.headline')}
          onChange={(e) => edit((d) => { (d.header ??= {}).headline = e.target.value })} />
        {(content.header?.contacts ?? []).map((c, ci) => (
          <div key={ci} className="flex gap-2">
            <Input className="w-32" value={c.label} aria-label={t('career.documents.contactLabel')}
              onChange={(e) => edit((d) => { d.header!.contacts![ci].label = e.target.value })} />
            <Input className="flex-1" value={c.value} aria-label={t('career.documents.contactValue')}
              onChange={(e) => edit((d) => { d.header!.contacts![ci].value = e.target.value })} />
            <Order label={c.label} onUp={() => edit((d) => move(d.header!.contacts!, ci, -1))} onDown={() => edit((d) => move(d.header!.contacts!, ci, 1))}
              onRemove={() => edit((d) => { d.header!.contacts!.splice(ci, 1) })} />
          </div>
        ))}
        <Button className="self-start" icon={<PlusOutlined />} onClick={() => edit((d) => { ((d.header ??= {}).contacts ??= []).push({ label: '', value: '' }) })}>
          {t('career.documents.addContact')}
        </Button>
      </section>
      <section className={box} style={boxStyle} aria-label={t('career.documents.summary')}>
        <strong>{t('career.documents.summary')}</strong>
        <Input.TextArea value={content.summary ?? ''} autoSize={{ minRows: 2, maxRows: 8 }} aria-label={t('career.documents.summary')}
          onChange={(e) => edit((d) => { d.summary = e.target.value })} />
      </section>
      {content.sections.map(section)}
      <Button className="self-start" icon={<PlusOutlined />} onClick={() => edit((d) => { d.sections.push({ kind: 'text', title: '', body: '' }) })}>
        {t('career.documents.addTextSection')}
      </Button>
    </div>
  )
}
