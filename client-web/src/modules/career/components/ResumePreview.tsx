import { forwardRef } from 'react'
import type { AchievementLanguage, DocumentContent, DocumentSection, ResumeSectionKind, ResumeTemplate } from '../models'
import { RESUME_WORDS } from '../lib/resume'
import './resume.css'

/** One resume rendered with a template, at A4 size; `resume-print` makes it the only thing "Export PDF" prints. */
export const ResumePreview = forwardRef<HTMLDivElement, { content: DocumentContent; template: ResumeTemplate; language: AchievementLanguage }>(
  function ResumePreview({ content, template, language }, ref) {
    const words = RESUME_WORDS[language]
    const title = (s: DocumentSection) => s.title || words[s.kind as ResumeSectionKind]
    const header = (
      <header>
        <h1>{content.header?.fullName}</h1>
        {content.header?.headline && <p className="resume-headline">{content.header.headline}</p>}
        {template !== 'two-column' && !!content.header?.contacts?.length && (
          <p className="resume-contacts">{content.header.contacts.map((c) => c.value).join(' · ')}</p>
        )}
      </header>
    )
    const summary = content.summary?.trim() && (
      <section><h2>{words.summary}</h2><p className="resume-pre">{content.summary}</p></section>
    )
    const section = (s: DocumentSection, i: number) => {
      if (s.kind === 'skills')
        return !!s.groups?.length && (
          <section key={i}><h2>{title(s)}</h2>{s.groups.map((g) => <p key={g.label}><strong>{g.label}:</strong> {g.items.join(', ')}</p>)}</section>
        )
      if (s.kind === 'text')
        return <section key={i}>{s.title && <h2>{s.title}</h2>}<p className="resume-pre">{s.body}</p></section>
      return !!s.items?.length && (
        <section key={i}>
          <h2>{title(s)}</h2>
          {s.items.map((item, j) => (
            <div key={j} className="resume-item">
              <div className="resume-item-line">
                <h3>{[item.title, item.company ?? item.institution].filter(Boolean).join(' · ')}</h3>
                <span className="resume-muted">{item.period}</span>
              </div>
              {!!item.bullets?.length && <ul>{item.bullets.filter((b) => b.text.trim()).map((b, k) => <li key={k}>{b.text}</li>)}</ul>}
            </div>
          ))}
        </section>
      )
    }

    if (template === 'two-column') {
      const side = content.sections.map((s, i) => [s, i] as const).filter(([s]) => s.kind === 'skills' || s.kind === 'education')
      const main = content.sections.map((s, i) => [s, i] as const).filter(([s]) => s.kind !== 'skills' && s.kind !== 'education')
      return (
        <div ref={ref} className="resume-sheet resume-print resume-two-column">
          {header}
          <div className="resume-columns">
            <aside>
              {!!content.header?.contacts?.length && (
                <section><h2>{language === 'en' ? 'Contact' : 'Contato'}</h2>{content.header.contacts.map((c) => <p key={c.label + c.value}>{c.value}</p>)}</section>
              )}
              {side.map(([s, i]) => section(s, i))}
            </aside>
            <main>{summary}{main.map(([s, i]) => section(s, i))}</main>
          </div>
        </div>
      )
    }
    return (
      <div ref={ref} className={`resume-sheet resume-print resume-${template}`}>
        {header}
        {summary}
        {content.sections.map(section)}
      </div>
    )
  },
)
