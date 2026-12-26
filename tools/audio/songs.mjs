// Renders the web version's songs to WAV. Reads ./overdrive, writes only to Assets/Resources/Audio/Music.
import { writeFileSync } from 'node:fs';
import { composeSong, SONG_RATE } from '../../overdrive/src/audio/song.ts';
for (const id of process.argv.slice(2)) {
  const [l, r] = composeSong(id); let p = 0; for (let i = 0; i < l.length; i++) p = Math.max(p, Math.abs(l[i]), Math.abs(r[i]));
  const b = Buffer.alloc(44 + l.length * 4), g = 29000 / p; b.write('RIFF', 0); b.writeUInt32LE(36 + l.length * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22); b.writeUInt32LE(SONG_RATE, 24); b.writeUInt32LE(SONG_RATE * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(l.length * 4, 40);
  for (let i = 0; i < l.length; i++) { b.writeInt16LE(Math.round(l[i] * g), 44 + i * 4); b.writeInt16LE(Math.round(r[i] * g), 46 + i * 4); }
  writeFileSync(`Assets/Resources/Audio/Music/${id}.wav`, b); console.log(id, (l.length / SONG_RATE).toFixed(1), 's');
}
