import { z } from 'zod'

// zod probes for `new Function`, which the content security policy blocks and reports.
// Schemas are created when their modules load, so main.tsx imports this first.
z.config({ jitless: true })
