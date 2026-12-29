import { useId } from 'react'
import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import type { AdminSection, AllowedGroup } from '../adminSection'

function SectionRow({ label, description, icon: Icon, path }: AdminSection) {
  return (
    <li className="flex items-center gap-3 border-b py-3">
      <Icon className="size-5 shrink-0 text-primary-text" />
      <div className="min-w-0 flex-1">
        <p className="font-medium break-words">{label}</p>
        <p className="text-[13px] leading-[18px] break-words text-muted-foreground">
          {description}
        </p>
      </div>
      <Button asChild variant="outline" className="h-11 md:h-9">
        <Link to={path} aria-label={`Open ${label}`}>
          Open
        </Link>
      </Button>
    </li>
  )
}

export function SectionList({ heading, sections }: AllowedGroup) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId} className="flex flex-col gap-2">
      <h2 id={headingId} className="text-lg font-semibold">
        {heading}
      </h2>
      <ul className="border-t">
        {sections.map((section) => (
          <SectionRow key={section.path} {...section} />
        ))}
      </ul>
    </section>
  )
}
