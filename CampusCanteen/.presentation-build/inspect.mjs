import fs from 'node:fs/promises';
import { FileBlob, PresentationFile } from 'file:///C:/Program%20Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1208-852-0_26.1208.852.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs';

const root = 'C:/Users/casan/Desktop/PROIECT.NET2026/CampusCanteen/.presentation-build';
const input = `${root}/source.pptx`;
const presentation = await PresentationFile.importPptx(await FileBlob.load(input));
const content = await presentation.inspect({
  select: '$.slides[*]',
  include: ['id','index','layout','title','elements.id','elements.kind','elements.name','elements.text','elements.position','elements.style','notes.text'],
});
await fs.writeFile(`${root}/source-inspect.json`, JSON.stringify(content.records, null, 2));
for (const [index, slide] of presentation.slides.items.entries()) {
  const png = await presentation.export({slide, format:'png', scale:1});
  await fs.writeFile(`${root}/source-slide-${String(index+1).padStart(2,'0')}.png`, new Uint8Array(await png.arrayBuffer()));
}
const montage = await presentation.export({format:'webp', montage:true, scale:0.3});
await fs.writeFile(`${root}/source-montage.webp`, new Uint8Array(await montage.arrayBuffer()));
console.log(JSON.stringify({slides:presentation.slides.items.length, records:content.records.length, size:presentation.slideSize}, null, 2));
