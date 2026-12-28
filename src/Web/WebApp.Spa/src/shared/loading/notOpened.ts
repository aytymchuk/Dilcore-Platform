import { productName } from './productName'

// The heading of what takes the loader's place when something could not be opened.
export function notOpened(name: string = productName) {
  return `${name} did not open`
}
