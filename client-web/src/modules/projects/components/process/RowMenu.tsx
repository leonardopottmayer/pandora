import { Button, Dropdown } from 'antd'
import type { MenuProps } from 'antd'
import { EllipsisOutlined } from '@ant-design/icons'

/** The `⋯` menu at the end of a row; it doesn't open the row. */
export function RowMenu({ label, items }: { label: string; items: MenuProps['items'] }) {
  return (
    <span onClick={(e) => e.stopPropagation()}>
      <Dropdown trigger={['click']} placement="bottomRight" menu={{ items }}>
        <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={label} />
      </Dropdown>
    </span>
  )
}
