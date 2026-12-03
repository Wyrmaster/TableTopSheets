import type { MemberCharacterClassDto } from '@/api'

/**
 * Classes as `Wizard 3 / Fighter 1`
 *
 * @param classes levels per class
 */
export const characterClasses = (classes: MemberCharacterClassDto[]): string => {
  return classes
    .map((entry) => `${entry.className} ${entry.level}`)
    .join(' / ')
}
