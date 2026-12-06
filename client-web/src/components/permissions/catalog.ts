// The permission catalog as the backend declares it (Admin's GET /admin/catalog), and the helpers every
// screen that picks permissions needs.

export interface CatalogAction {
  /** Full key, `module.resource.action`. */
  key: string
  action: string
  /** Keys this one depends on (the resource's `read`). */
  requires: string[]
}

export interface CatalogResource {
  key: string
  /** The flag that gates the resource, if any. */
  feature: string | null
  actions: CatalogAction[]
}

export interface CatalogModule {
  key: string
  resources: CatalogResource[]
}

/** Keys in the set whose dependency (the resource's `read`) is not in it. */
export function missingDependencies(keys: ReadonlySet<string>, catalog: CatalogModule[]): string[] {
  return catalog.flatMap((m) =>
    m.resources.flatMap((r) =>
      r.actions.filter((a) => keys.has(a.key) && a.requires.some((dep) => !keys.has(dep))).map((a) => a.key),
    ),
  )
}

/**
 * A catalog made of the keys a user holds (`/identity/me`), for screens that cannot read Admin's. Each
 * action depends on its resource's `read`, as the backend declares it.
 */
export function catalogFromKeys(keys: readonly string[]): CatalogModule[] {
  const modules = new Map<string, Map<string, CatalogAction[]>>()
  for (const key of [...keys].sort()) {
    const [module, resource, action] = key.split('.')
    if (!module || !resource || !action) continue
    const resources = modules.get(module) ?? modules.set(module, new Map()).get(module)!
    const actions = resources.get(resource) ?? resources.set(resource, []).get(resource)!
    const read = `${module}.${resource}.read`
    actions.push({ key, action, requires: action !== 'read' && keys.includes(read) ? [read] : [] })
  }
  return [...modules].map(([key, resources]) => ({
    key,
    resources: [...resources].map(([rkey, actions]) => ({ key: rkey, feature: null, actions })),
  }))
}
