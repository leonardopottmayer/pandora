import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Tree, Typography, theme } from 'antd'
import type { DataNode } from 'antd/es/tree'
import { AppstoreOutlined, DisconnectOutlined, EllipsisOutlined, FolderOutlined, InboxOutlined } from '@ant-design/icons'
import { buildFolderTree, isFolderPlace, type LibraryFolderNode, type LibraryPlace } from './libraryFolders'
import type { LibraryFolder, LibraryTree } from './models'

interface LibraryFolderPanelProps {
  tree: LibraryTree | undefined
  place: LibraryPlace
  onPlaceChange: (place: LibraryPlace) => void
  /** The folder menu's actions; without them the panel only navigates (a picker). */
  folderActions?: {
    onCreate: (parentId: string) => void
    onRename: (folder: LibraryFolder) => void
    onMove: (folder: LibraryFolder) => void
    onDelete: (folder: LibraryFolder) => void
  }
}

/** The library's places: every file, the root, the unused ones, and the folder tree with each folder's menu. */
export function LibraryFolderPanel({
  tree,
  place,
  onPlaceChange,
  folderActions,
}: LibraryFolderPanelProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const folders = tree?.folders ?? []

  const placeButton = (key: LibraryPlace, icon: ReactNode, label: string, count?: number) => (
    <button
      type="button"
      className="flex w-full cursor-pointer items-center gap-2 rounded-md px-2 py-1.5 text-left hover:bg-[var(--ant-color-fill-tertiary)]"
      style={place === key ? { background: token.colorPrimaryBg, color: token.colorPrimary } : undefined}
      onClick={() => onPlaceChange(key)}
    >
      {icon}
      <span className="flex-1 truncate">{label}</span>
      <Typography.Text type="secondary" className="text-xs tabular-nums">
        {count ?? ''}
      </Typography.Text>
    </button>
  )

  const toData = (nodes: LibraryFolderNode[]): DataNode[] =>
    nodes.map((node) => ({
      key: node.id,
      title: (
        <span className="group flex min-w-0 items-center gap-1.5">
          <FolderOutlined />
          <span className="flex-1 truncate">{node.name}</span>
          <Typography.Text type="secondary" className={`text-xs tabular-nums ${folderActions ? 'group-hover:hidden' : ''}`}>
            {node.fileCount || ''}
          </Typography.Text>
          {folderActions && (
            <Dropdown
              trigger={['click']}
              menu={{
                items: [
                  { key: 'new', label: t('files.library.newSubfolder'), onClick: () => folderActions.onCreate(node.id) },
                  { key: 'rename', label: t('files.library.rename'), onClick: () => folderActions.onRename(node) },
                  { key: 'move', label: t('files.library.moveTo'), onClick: () => folderActions.onMove(node) },
                  { type: 'divider' },
                  { key: 'delete', danger: true, label: t('common.delete'), onClick: () => folderActions.onDelete(node) },
                ],
              }}
            >
              <Button
                type="text"
                size="small"
                className="hidden group-hover:inline-flex [@media(hover:none)]:inline-flex"
                icon={<EllipsisOutlined />}
                aria-label={t('files.library.folderActions', { name: node.name })}
                onClick={(e) => e.stopPropagation()}
              />
            </Dropdown>
          )}
        </span>
      ),
      children: node.children.length ? toData(node.children) : undefined,
    }))

  return (
    <div className="flex flex-col gap-1">
      {placeButton('all', <AppstoreOutlined />, t('files.library.all'), tree?.totalFileCount)}
      {placeButton('root', <InboxOutlined />, t('files.library.root'), tree?.rootFileCount)}
      {placeButton('unused', <DisconnectOutlined />, t('files.library.unused'))}
      <Typography.Text type="secondary" className="mt-3 px-2 text-xs font-semibold uppercase tracking-wider">
        {t('files.library.folders')}
      </Typography.Text>
      {folders.length === 0 ? (
        <Typography.Text type="secondary" className="px-2 text-xs">
          {t('files.library.noFolders')}
        </Typography.Text>
      ) : (
        <Tree
          // Remounted when the folders first arrive, so they start expanded.
          key={tree ? 'loaded' : 'loading'}
          blockNode
          defaultExpandAll
          selectedKeys={isFolderPlace(place) ? [place] : []}
          onSelect={(keys) => keys.length && onPlaceChange(String(keys[0]))}
          treeData={toData(buildFolderTree(folders))}
          style={{ background: 'transparent' }}
        />
      )}
    </div>
  )
}
