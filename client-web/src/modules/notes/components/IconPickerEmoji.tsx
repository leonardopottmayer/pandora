import EmojiPicker, { EmojiStyle, Theme } from 'emoji-picker-react'
import { useTranslation } from 'react-i18next'
import { usePreferences } from '@/modules/identity/context/preferences-context'

/**
 * Every emoji, searchable in the user's language. Its own file so the picker and its data load only
 * when the Emoji tab opens. Native style: the emoji are the system's, not images from a CDN.
 */
export default function IconPickerEmoji({ onPick }: { onPick: (emoji: string) => void }) {
  const { t, i18n } = useTranslation()
  const { isDark } = usePreferences()
  const portuguese = i18n.language.startsWith('pt')

  return (
    <EmojiPicker
      onEmojiClick={(data) => onPick(data.emoji)}
      emojiStyle={EmojiStyle.NATIVE}
      theme={isDark ? Theme.DARK : Theme.LIGHT}
      emojiData={portuguese ? () => import('emoji-picker-react/data/emojis-pt') : undefined}
      labels={{ searchPlaceholder: t('notes.iconPicker.emojiSearch') }}
      previewConfig={{ showPreview: false }}
      lazyLoadEmojis
      width="100%"
      height={340}
    />
  )
}
