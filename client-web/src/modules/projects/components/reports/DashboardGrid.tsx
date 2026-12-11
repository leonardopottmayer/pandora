import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Grid, Tooltip, Typography, theme } from 'antd'
import {
  ArrowDownOutlined,
  ArrowLeftOutlined,
  ArrowRightOutlined,
  ArrowUpOutlined,
  ColumnHeightOutlined,
  ColumnWidthOutlined,
  DeleteOutlined,
  EditOutlined,
  MinusOutlined,
  PlusOutlined,
} from '@ant-design/icons'
import type { DashboardWidget, SavedQueryDto } from '../../models'
import { GRID_COLUMNS, moveWidget, resizeWidget, type Direction } from '../../lib/reports'
import { ReportView } from './ReportView'

const ROW_HEIGHT = 96

interface DashboardGridProps {
  projectKey: string
  saved: SavedQueryDto[]
  widgets: DashboardWidget[]
  /** Given while editing: the grid shows each widget's controls and reports every change. */
  onChange?: (widgets: DashboardWidget[]) => void
  onEdit?: (index: number) => void
  onOpen?: (itemKey: string) => void
}

/** The widgets on a 12-column grid (one column on a phone, in reading order); in edit mode, with move and size controls. */
export function DashboardGrid({ projectKey, saved, widgets, onChange, onEdit, onOpen }: DashboardGridProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const wide = Grid.useBreakpoint().md
  const editing = !!onChange
  const order = widgets.map((w, i) => ({ w, i })).sort((a, b) => a.w.y - b.w.y || a.w.x - b.w.x)

  const move = (i: number, d: Direction) => onChange?.(moveWidget(widgets, i, d))
  const resize = (i: number, dw: number, dh: number) => onChange?.(resizeWidget(widgets, i, dw, dh))
  const icon = (title: string, node: ReactNode, onClick: () => void) => (
    <Tooltip title={title}>
      <Button size="small" type="text" icon={node} aria-label={title} onClick={onClick} />
    </Tooltip>
  )

  return (
    <div
      className={wide ? 'grid gap-4' : 'flex flex-col gap-4'}
      style={wide ? { gridTemplateColumns: `repeat(${GRID_COLUMNS}, minmax(0, 1fr))`, gridAutoRows: ROW_HEIGHT } : undefined}
    >
      {order.map(({ w, i }) => (
        <div
          key={w.id || `new-${i}`}
          data-testid="widget"
          className="flex min-w-0 flex-col gap-2 overflow-hidden rounded-xl p-3"
          style={{
            border: `1px solid ${editing ? token.colorPrimaryBorder : token.colorBorderSecondary}`,
            background: token.colorBgContainer,
            ...(wide ? { gridColumn: `${w.x + 1} / span ${w.w}`, gridRow: `${w.y + 1} / span ${w.h}` } : { height: w.h * ROW_HEIGHT }),
          }}
        >
          <div className={`flex shrink-0 gap-1 ${editing ? 'flex-col' : 'items-center justify-between'}`}>
            <Typography.Text strong ellipsis>
              {w.title || t(`projects.reports.kinds.${w.kind}`)}
            </Typography.Text>
            {editing && (
              <div className="flex flex-wrap">
                {icon(t('projects.dashboards.moveLeft'), <ArrowLeftOutlined />, () => move(i, 'left'))}
                {icon(t('projects.dashboards.moveRight'), <ArrowRightOutlined />, () => move(i, 'right'))}
                {icon(t('projects.dashboards.moveUp'), <ArrowUpOutlined />, () => move(i, 'up'))}
                {icon(t('projects.dashboards.moveDown'), <ArrowDownOutlined />, () => move(i, 'down'))}
                {icon(t('projects.dashboards.narrower'), <><ColumnWidthOutlined /><MinusOutlined /></>, () => resize(i, -1, 0))}
                {icon(t('projects.dashboards.wider'), <><ColumnWidthOutlined /><PlusOutlined /></>, () => resize(i, 1, 0))}
                {icon(t('projects.dashboards.shorter'), <><ColumnHeightOutlined /><MinusOutlined /></>, () => resize(i, 0, -1))}
                {icon(t('projects.dashboards.taller'), <><ColumnHeightOutlined /><PlusOutlined /></>, () => resize(i, 0, 1))}
                {icon(t('common.edit'), <EditOutlined />, () => onEdit?.(i))}
                {icon(t('common.delete'), <DeleteOutlined />, () => onChange(widgets.filter((_, j) => j !== i)))}
              </div>
            )}
          </div>
          <div className="min-h-0 flex-1">
            <ReportView projectKey={projectKey} spec={w} saved={saved} onOpen={onOpen} />
          </div>
        </div>
      ))}
    </div>
  )
}
