import QRCode from 'qrcode'
import { useEffect, useState } from 'react'

export function QrCode({ text, size = 220 }: { text: string; size?: number }) {
  const [svg, setSvg] = useState('')
  useEffect(() => {
    QRCode.toString(text, { type: 'svg', margin: 1, errorCorrectionLevel: 'M', color: { dark: '#1d2a24', light: '#f3e2c3' } })
      .then(setSvg)
      .catch(() => setSvg(''))
  }, [text])
  return (
    <div
      role="img"
      aria-label={`QR code to join: ${text}`}
      style={{ width: `calc(${size}px * var(--px, 1))`, height: `calc(${size}px * var(--px, 1))`, borderRadius: 16, overflow: 'hidden', background: 'var(--kraft)' }}
      dangerouslySetInnerHTML={{ __html: svg }}
    />
  )
}
