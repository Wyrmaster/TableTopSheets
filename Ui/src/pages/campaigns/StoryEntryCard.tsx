import { Badge, Button, Card, Flex, Heading, HStack, Stack, Text } from '@chakra-ui/react'
import { type StoryEntryDto } from '@/api'
import { Icon } from '@/components/Icon'
import { deleteIcon, editIcon } from '@/components/icons'
import { formatEntryDate } from './campaigns'
import { EntryNotes } from './EntryNotes'

interface StoryEntryCardProps {
  entry: StoryEntryDto
  /** Edit and delete are offered (DM, not archived) */
  manage: boolean
  onEdit: (entry: StoryEntryDto) => void
  onDelete: (entry: StoryEntryDto) => void
  /** Notes of the entry changed */
  onChanged: () => void
}

/** A story entry: date, title, text (plain, line breaks kept) and its notes */
export const StoryEntryCard = ({
  entry,
  manage,
  onEdit,
  onDelete,
  onChanged,
}: StoryEntryCardProps) => (
  <Card.Root>
    <Card.Body gap='3'>
      <Flex
        gap='2'
        justify='space-between'
        align='flex-start'
      >
        <Stack
          gap='1'
          minW='0'
        >
          <HStack
            gap='2'
            wrap='wrap'
          >
            <Text
              fontSize='sm'
              color='fg.muted'
            >
              {formatEntryDate(entry.date)}
            </Text>
            {entry.dmOnly && <Badge colorPalette='purple'>DM only</Badge>}
          </HStack>
          <Heading
            size='lg'
            wordBreak='break-word'
          >
            {entry.title}
          </Heading>
        </Stack>
        {manage && (
          <HStack
            gap='0'
            flexShrink='0'
          >
            <Button
              size='sm'
              variant='ghost'
              aria-label='Edit entry'
              onClick={() => onEdit(entry)}
            >
              <Icon path={editIcon} />
            </Button>
            <Button
              size='sm'
              variant='ghost'
              colorPalette='red'
              aria-label='Delete entry'
              onClick={() => onDelete(entry)}
            >
              <Icon path={deleteIcon} />
            </Button>
          </HStack>
        )}
      </Flex>
      {entry.text && (
        <Text
          whiteSpace='pre-wrap'
          wordBreak='break-word'
        >
          {entry.text}
        </Text>
      )}
      <EntryNotes
        entry={entry}
        onChanged={onChanged}
      />
    </Card.Body>
  </Card.Root>
)
