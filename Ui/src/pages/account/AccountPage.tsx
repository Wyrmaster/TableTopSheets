import {
  Alert,
  Box,
  Button,
  Card,
  Dialog,
  Field,
  Heading,
  Input,
  Link,
  Portal,
  Spinner,
  Stack,
  Text,
} from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router'
import { DeleteCurrentUserIntent, GetCurrentUserIntent, problemMessages, useApi } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useIntentQuery } from '@/hooks/useIntentQuery'

/**
 * The signed in user and the danger zone to delete the account
 */
export const AccountPage = () => {
  const user = useIntentQuery(() => new GetCurrentUserIntent(), 'current-user')
  const [blocked, setBlocked] = useState<string[]>([])

  return (
    <Stack
      gap='5'
      px={{
        base: '4',
        md: '6',
      }}
      py={{
        base: '5',
        md: '7',
      }}
      maxW='3xl'
    >
      <Heading size='2xl'>Account</Heading>
      {user.problem && <Text color='fg.error'>{problemMessages(user.problem).join(' ')}</Text>}
      {user.loading && !user.data && <Spinner />}
      {user.data && (
        <Card.Root>
          <Card.Body gap='1'>
            <Heading
              size='md'
              wordBreak='break-word'
            >
              {user.data.userName}
            </Heading>
            {user.data.email && (
              <Text
                color='fg.muted'
                wordBreak='break-word'
              >
                {user.data.email}
              </Text>
            )}
            <Text color='fg.muted'>{user.data.characterCount} characters</Text>
          </Card.Body>
        </Card.Root>
      )}

      {user.data && (
        <DangerZone
          userName={user.data.userName}
          blocked={blocked}
          onBlocked={setBlocked}
        />
      )}
      <ApiHint>
        <code>GET /api/users/me</code>, <code>DELETE /api/users/me</code>
      </ApiHint>
    </Stack>
  )
}

interface DangerZoneProps {
  userName: string
  blocked: string[]
  onBlocked: (messages: string[]) => void
}

const DangerZone = ({
  userName,
  blocked,
  onBlocked,
}: DangerZoneProps) => (
  <Card.Root borderColor='red.muted'>
    <Card.Body gap='3'>
      <Heading
        size='md'
        color='fg.error'
      >
        Delete account
      </Heading>
      <Text color='fg.muted'>
        The account, all its characters, its campaign memberships and its notes are deleted for good. You can't delete
        the account while you are the DM of a campaign.
      </Text>
      {blocked.length > 0 && (
        <Alert.Root status='error'>
          <Alert.Indicator />
          <Alert.Content>
            <Alert.Title>The account can't be deleted yet</Alert.Title>
            <Alert.Description>
              <Stack gap='1'>
                {blocked.map((message) => (
                  <Text
                    key={message}
                    wordBreak='break-word'
                  >
                    {message}
                  </Text>
                ))}
                <Text>
                  Hand the DM role over to a player or delete the campaigns first, then try again.{' '}
                  <Link
                    asChild
                    colorPalette='brand'
                    textDecoration='underline'
                  >
                    <RouterLink to='/campaigns'>Open my campaigns</RouterLink>
                  </Link>
                </Text>
              </Stack>
            </Alert.Description>
          </Alert.Content>
        </Alert.Root>
      )}
      <Box>
        <DeleteDialog
          userName={userName}
          onBlocked={onBlocked}
        />
      </Box>
    </Card.Body>
  </Card.Root>
)

/**
 * Confirm dialog that asks for the user name before the account is deleted
 */
const DeleteDialog = ({ userName, onBlocked }: Pick<DangerZoneProps, 'userName' | 'onBlocked'>) => {
  const { execute, signOut } = useApi()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [typed, setTyped] = useState('')
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState<string[]>([])

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    const result = await execute(new DeleteCurrentUserIntent())
    setBusy(false)
    if (result.ok) {
      signOut()
      navigate('/login', { replace: true })
      return
    }

    // 422: the user is DM of campaigns, shown on the page; anything else stays in the dialog
    if (result.status === 422) {
      onBlocked(problemMessages(result.problem))
      setOpen(false)
    }
    else {
      setProblem(problemMessages(result.problem))
    }
  }

  return (
    <Dialog.Root
      placement='center'
      open={open}
      onOpenChange={(details) => {
        setOpen(details.open)
        setTyped('')
        setProblem([])
      }}
    >
      <Dialog.Trigger asChild>
        <Button
          colorPalette='red'
          variant='outline'
        >
          Delete account
        </Button>
      </Dialog.Trigger>
      <Portal>
        <Dialog.Backdrop />
        <Dialog.Positioner>
          <Dialog.Content>
            <form onSubmit={submit}>
              <Dialog.Header>
                <Dialog.Title>Delete account</Dialog.Title>
              </Dialog.Header>
              <Dialog.Body>
                <Stack gap='4'>
                  <Text>This cannot be undone. Type your user name <b>{userName}</b> to confirm.</Text>
                  <Field.Root>
                    <Input
                      value={typed}
                      onChange={(event) => setTyped(event.target.value)}
                      autoComplete='off'
                      autoFocus
                    />
                  </Field.Root>
                  {problem.map((message) => (
                    <Text
                      key={message}
                      color='fg.error'
                    >
                      {message}
                    </Text>
                  ))}
                </Stack>
              </Dialog.Body>
              <Dialog.Footer>
                <Dialog.ActionTrigger asChild>
                  <Button variant='outline'>Cancel</Button>
                </Dialog.ActionTrigger>
                <Button
                  type='submit'
                  colorPalette='red'
                  loading={busy}
                  disabled={typed !== userName}
                >
                  Delete account
                </Button>
              </Dialog.Footer>
            </form>
          </Dialog.Content>
        </Dialog.Positioner>
      </Portal>
    </Dialog.Root>
  )
}
