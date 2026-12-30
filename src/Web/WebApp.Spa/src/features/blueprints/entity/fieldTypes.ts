import {
  Barcode,
  Calendar,
  File,
  Hash,
  List,
  type LucideIcon,
  SquareCheck,
  SquareText,
  Type,
} from 'lucide-react'

// In the order in which they are offered.
export const fieldTypeNames = [
  'String',
  'Number',
  'Boolean',
  'DateTime',
  'File',
  'Identifier',
  'Object',
  'Array',
] as const

export type FieldType = (typeof fieldTypeNames)[number]

type TypeInfo = { label: string; explanation: string; icon: LucideIcon }

export const fieldTypes: Record<FieldType, TypeInfo> = {
  String: { label: 'Text', explanation: 'Names, notes, addresses', icon: Type },
  Number: { label: 'Number', explanation: 'Amounts and quantities', icon: Hash },
  Boolean: { label: 'Yes or no', explanation: 'A simple switch', icon: SquareCheck },
  DateTime: { label: 'Date and time', explanation: 'When something happens', icon: Calendar },
  File: { label: 'File', explanation: 'A photo or document', icon: File },
  Identifier: { label: 'ID or code', explanation: 'Order numbers, barcodes', icon: Barcode },
  Object: {
    label: 'Group of fields',
    explanation: 'Fields that belong together',
    icon: SquareText,
  },
  Array: { label: 'List of items', explanation: 'The same fields, many times', icon: List },
}

// A field of this type holds other fields.
export function holdsFields(type: FieldType) {
  return type === 'Object' || type === 'Array'
}

// The levels of fields that an entity can have, from Blueprints.Domain.
export const maxDepth = 5
