import type { ReactNode } from 'react'

// The pictures of docs/design-system/assets/Illustrations. They are decoration, and drawn in place
// so that the content security policy has nothing to load.
function Picture({ className, children }: { className: string; children: ReactNode }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 160 120"
      className={className}
      fill="none"
      stroke="#5e6ad2"
      strokeWidth="3"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <circle cx="80" cy="60" r="54" fill="#5e6ad2" fillOpacity="0.12" stroke="none" />
      {children}
    </svg>
  )
}

export function NoRecordsPicture() {
  return (
    <Picture className="h-30 w-40">
      <rect x="44" y="30" width="72" height="60" rx="6" />
      <path d="M56 46h48M56 60h48M56 74h28" />
    </Picture>
  )
}

export function NoMatchesPicture() {
  return (
    <Picture className="h-21 w-28">
      <circle cx="74" cy="54" r="22" />
      <path d="M90 70l18 18" />
    </Picture>
  )
}
