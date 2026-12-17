// Cliente HTTP mínimo. Las rutas son relativas: Vite (dev) o Nginx (Docker) las envían a la API
export async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url)
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}`)
  return res.json() as Promise<T>
}

export async function getText(url: string): Promise<string> {
  const res = await fetch(url)
  return res.text()
}
