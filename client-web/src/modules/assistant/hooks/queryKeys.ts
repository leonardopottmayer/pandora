// Central query key factory for the assistant module.
export const assistantKeys = {
  all: ['assistant'] as const,
  profile: () => [...assistantKeys.all, 'profile'] as const,
  providers: () => [...assistantKeys.all, 'providers'] as const,
  invocations: () => [...assistantKeys.all, 'invocations'] as const,
  usage: () => [...assistantKeys.all, 'usage'] as const,
  voices: () => [...assistantKeys.all, 'voices'] as const,
}
