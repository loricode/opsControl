// Logo de OpsControl: un radar dentro de un escudo (el "centro de control")
export function Logo({ size = 32 }: { size?: number }) {
  return (
    <svg viewBox="0 0 100 106" width={size} height={size} aria-hidden="true">
      <defs>
        <linearGradient id="oc-g" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stopColor="#8B5CF6" />
          <stop offset=".55" stopColor="#3B82F6" />
          <stop offset="1" stopColor="#22D3EE" />
        </linearGradient>
        <linearGradient id="oc-b" x1="0" y1="0" x2="1" y2="0">
          <stop offset="0" stopColor="#fff" stopOpacity="0" />
          <stop offset="1" stopColor="#fff" stopOpacity=".85" />
        </linearGradient>
      </defs>
      <path d="M50 3 L95 19 L88 78 L50 103 L12 78 L5 19 Z" fill="url(#oc-g)" />
      <path d="M50 3 L95 19 L88 78 L50 103 Z" fill="rgba(0,0,0,.16)" />
      <g fill="none" stroke="#fff" strokeWidth="4.5" strokeLinecap="round">
        <circle cx="50" cy="54" r="27" opacity=".95" />
        <circle cx="50" cy="54" r="15" opacity=".7" />
      </g>
      <path d="M50 54 L50 27 A27 27 0 0 1 73.4 40.5 Z" fill="url(#oc-b)" />
      <circle cx="50" cy="54" r="5" fill="#fff" />
      <circle cx="64" cy="44" r="4" fill="#FDE68A" />
    </svg>
  )
}
