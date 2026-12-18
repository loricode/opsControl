// /health responde texto plano y no está en OpenAPI: se pide a mano
export async function getHealth(signal?: AbortSignal): Promise<boolean> {
  const response = await fetch('/health', { signal })
  return (await response.text()) === 'Healthy'
}
