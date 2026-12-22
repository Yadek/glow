// Dev-only SVG rasterization. The application does not ship a JS runtime.
import { Resvg } from '@resvg/resvg-js'
import { readFileSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
process.chdir(fileURLToPath(new URL('../', import.meta.url)))

const logo = readFileSync('assets/glow.svg', 'utf8')
function png(svg, width) {
  return new Resvg(svg, {fitTo: {mode: 'width', value: width},
    font: {defaultFontFamily: process.platform === 'win32' ? 'Segoe UI' : 'Arial'}
  }).render().asPng()
}
writeFileSync('assets/glow.png', png(logo, 256))

const sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
const header = Buffer.alloc(6 + sizes.length * 16)
header.writeUInt16LE(1, 2)
header.writeUInt16LE(sizes.length, 4)
let pos = header.length
const icons = sizes.map((size, i) => {
  const data = png(logo, size)
  const base = 6 + i * 16
  header[base] = header[base+1] = size % 256
  header.writeUInt16LE(1, base+4)
  header.writeUInt16LE(32, base+6)
  header.writeUInt32LE(data.length, base+8)
  header.writeUInt32LE(pos, base+12)
  pos += data.length
  return data
})
writeFileSync('src/Glow/glow.ico', Buffer.concat([header, ...icons]))

const ink = '#0c0d0f', paper = '#f6f7f8'
const font = process.platform === 'win32' ? 'Segoe UI' : 'Arial'
const svg = (w,h,body) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`

// Original lettering. The curves overshoot the baseline slightly.
const word = `<g fill="none" stroke="${paper}" stroke-width="15">
  <path d="M81 33 C77 20 64 12 48 12 C24 12 9 29 9 53 C9 77 25 94 48 94 C69 94 84 80 84 56 H49 M108 6 V100"/>
  <circle cx="160" cy="67" r="27"/>
  <path fill="${paper}" stroke="none" d="M197 34H213L224 81L238 34H252L266 81L277 34H293L274 100H258L245 56L232 100H216Z"/>
</g>`
const mark = logo.slice(logo.indexOf('<g'), logo.indexOf('</svg>')).replace(/#f7f8fa/g,paper)
const lockup = `<g transform="translate(-12 -2) scale(.52)">${mark}<rect x="76" y="195" width="104" height="16" rx="8" fill="${paper}"/></g><g transform="translate(139 0)">${word}</g>`
writeFileSync('assets/wordmark.svg',svg(456,134,`<rect width="456" height="134" fill="${ink}"/><g transform="translate(12 12)">${lockup}</g>`))

// A magnified dimmer scale. Each successive vane exposes a longer, brighter edge.
function cover(social, ru = false) {
  const h = social ? 640 : 368
  const label = ru ? 'Яркость мониторов в Windows' : 'Monitor brightness for Windows'
  let body = `<rect width="1280" height="${h}" fill="${ink}"/>
    <g transform="translate(78 ${h/2-92}) scale(1.02)">${lockup}</g>
    <text x="81" y="${h/2+87}" font-size="31" font-family="${font}" fill="#bcbec4">${label}</text>
    <defs>
      <linearGradient id="face" x1="0%" x2="95%" y1="0%" y2="25%">
        <stop stop-color="#fcfcfd"/><stop offset=".18" stop-color="#d8dce2"/>
        <stop offset=".52" stop-color="#9ca4af"/><stop offset="1" stop-color="#454a54"/>
      </linearGradient>
      <linearGradient id="edge" x1="0%" x2="100%" y1="0%" y2="0%">
        <stop stop-color="#363b43"/><stop offset="1" stop-color="#0d0e10"/>
      </linearGradient>
    </defs>`
  for (let i=0;i<32;i++) {
    const t = i / 31
    const x = 611 + i * 22.8
    const length = (social ? 33 : 25) + (social ? 590 : 430) * Math.pow(t,1.58)
    const w = 3 + t * 11
    const y = h / 2 - length / 2
    body += `<g transform="translate(${x} ${y})" opacity="${.13+.87*Math.pow(t,.85)}">
      <rect x="3" y="0" width="${w+5}" height="${length}" rx="${w*.49}" fill="url(#edge)"/>
      <rect width="${w}" height="${length}" rx="${w*.49}" fill="url(#face)"/>
      </g>`
  }
  writeFileSync('assets/'+(social?'social-preview':ru?'banner-ru':'banner')+'.png',png(svg(1280,h,body),1280))
}
cover(false)
cover(false, true)
cover(true)
for (const [locale, text] of [['en','Download for Windows'],['ru','Скачать для Windows']]) {
  const body = `<rect x="1" y="1" width="274" height="46" rx="8" fill="#1c1d20" stroke="#52545a"/>
    <path d="M28 13v15m-7-7 7 7 7-7M18 29v5h20v-5" fill="none" stroke="${paper}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
    <text x="53" y="30" fill="${paper}" font-family="${font}" font-size="18" font-weight="bold">${text}</text>`
  writeFileSync('assets/download-'+locale+'.png',png(svg(276,48,body),552))
}
