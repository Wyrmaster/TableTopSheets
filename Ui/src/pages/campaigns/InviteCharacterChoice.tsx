import { Box, Card, Text } from '@chakra-ui/react'
import type { CharacterSummaryDto } from '@/api'

/**
 * Description line of a character: species, background and classes
 */
const describe = (character: CharacterSummaryDto) => {
  const classes = character.classes.map((entry) => `${entry.name} ${entry.level}`).join(' / ')
  return [character.species, character.background, classes].filter(Boolean).join(' · ')
}

/**
 * The user's own characters as selectable cards (radio group); they stack on phones
 */
export const InviteCharacterChoice = ({
  characters,
  selectedId,
  onSelect,
}: {
  characters: CharacterSummaryDto[]
  selectedId: string | null
  onSelect: (id: string) => void
}) => {
  return (
    <Box
      role='radiogroup'
      aria-label='Your characters'
      display='grid'
      gap='2'
      gridTemplateColumns={{
        base: '1fr',
        md: 'repeat(2, minmax(0, 1fr))',
      }}
    >
      {characters.map((character) => {
        const selected = character.id === selectedId

        return (
          <Card.Root
            key={character.id}
            role='radio'
            aria-checked={selected}
            tabIndex={0}
            cursor='pointer'
            borderColor={selected ? 'brand.solid' : undefined}
            borderWidth={selected ? '2px' : '1px'}
            _hover={{ borderColor: 'brand.solid' }}
            onClick={() => onSelect(character.id)}
            onKeyDown={(event) => {
              if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault()
                onSelect(character.id)
              }
            }}
          >
            <Card.Body
              gap='1'
              p='3'
            >
              <Text
                fontWeight='semibold'
                wordBreak='break-word'
              >
                {character.name}
              </Text>
              <Text
                fontSize='sm'
                color='fg.muted'
                wordBreak='break-word'
              >
                Level {character.level}{describe(character) ? ` · ${describe(character)}` : ''}
              </Text>
            </Card.Body>
          </Card.Root>
        )
      })}
    </Box>
  )
}
