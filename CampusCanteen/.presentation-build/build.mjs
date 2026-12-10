import fs from 'node:fs/promises';
import path from 'node:path';
import { FileBlob, Presentation, PresentationFile } from 'file:///C:/Program%20Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1208-852-0_26.1208.852.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs';
import { pathToFileURL } from 'node:url';

const ROOT = 'C:/Users/casan/Desktop/PROIECT.NET2026/CampusCanteen';
const BUILD = `${ROOT}/.presentation-build`;
const OUTPUT_DIR = `${ROOT}/docs`;
const FINAL = `${OUTPUT_DIR}/CampusCanteen-Sprint-Review-Pro.pptx`;
const { finalizePresentation, makeSpeakerNotesParagraphs } = await import(pathToFileURL(
  'C:/Users/casan/.codex/plugins/cache/openai-primary-runtime/presentations/26.1208.11412/skills/Presentations/container_tools/artifact_tool_utils.mjs',
).href);

const C = {
  bg: '#0B1420', panel: '#121F2C', panel2: '#172635', ink: '#F6F4EF', muted: '#A8B5C0',
  dim: '#718292', line: '#2A3A48', mint: '#8AD5B1', mintDark: '#19392F', orange: '#E18A5D',
  blue: '#8DB8D4', cream: '#F1EBDD', white: '#FFFFFF', red: '#D56B68',
};
const FONT = 'Arial';
const ppt = Presentation.create({ slideSize: { width: 1280, height: 720 } });

function shape(slide, name, geometry, x, y, w, h, fill='none', lineFill='none', lineWidth=0, radius) {
  return slide.shapes.add({
    name, geometry, position: { left:x, top:y, width:w, height:h }, fill,
    line: { style:'solid', fill:lineFill, width:lineWidth },
    ...(radius ? { borderRadius: radius } : {}),
  });
}
function rect(slide, name, x,y,w,h,fill,r=0) { return shape(slide,name,r?'roundRect':'rect',x,y,w,h,fill,'none',0,r||undefined); }
function rule(slide, x,y,w,color=C.line,h=1) { rect(slide,`rule-${x}-${y}`,x,y,w,h,color); }
function txt(slide, name, text, x,y,w,h, size=17, color=C.ink, bold=false, align='left', valign='top') {
  const s = shape(slide,name,'textbox',x,y,w,h,'none','none',0);
  s.text = text;
  s.text.style = { typeface:FONT, fontSize:`${size}pt`, color, bold, alignment:align, verticalAlignment:valign, wrap:'square', autoFit:'shrinkText', insets:0 };
  return s;
}
function notes(slide, cues, sources=[]) {
  slide.speakerNotes.text = makeSpeakerNotesParagraphs({ cues, sources });
}
function base(kicker,title,subtitle,num) {
  const s=ppt.slides.add(); s.background.fill=C.bg;
  txt(s,`kicker-${num}`,kicker.toUpperCase(),68,36,860,20,10.5,C.mint,true);
  txt(s,`title-${num}`,title,68,72,1120,56,30,C.ink,true);
  txt(s,`subtitle-${num}`,subtitle.replace(/[.]$/,''),68,137,1110,49,15.5,C.muted,false);
  rule(s,68,665,1144,C.line,1);
  txt(s,`footer-brand-${num}`,'CAMPUSCANTEEN   /   SPRINT REVIEW',68,680,600,18,9.5,C.dim,true);
  txt(s,`footer-date-${num}`,'9 DEC 2026',850,680,235,18,9.5,C.dim,false,'right');
  txt(s,`page-${num}`,String(num).padStart(2,'0'),1128,678,84,21,10,C.mint,true,'right');
  return s;
}
function label(slide,name,text,x,y,w,color=C.mint) { return txt(slide,name,text.toUpperCase(),x,y,w,18,10.5,color,true); }
function bulletLine(slide,name,text,x,y,w,size=15,color=C.ink) {
  rect(slide,`${name}-dot`,x,y+7,6,6,C.mint,3);
  txt(slide,`${name}-text`,text,x+18,y,w-18,44,size,color,false);
}
function step(slide,name,num,title,body,x,y,w) {
  txt(slide,`${name}-num`,num,x,y,44,34,21,C.mint,true);
  txt(slide,`${name}-title`,title,x,y+43,w,28,17,C.ink,true);
  txt(slide,`${name}-body`,body,x,y+80,w,66,13.5,C.muted,false);
}
function connector(slide,x1,y1,x2,color=C.mint) {
  const left=Math.min(x1,x2), top=Math.min(y1,y1+1), width=Math.max(2,x2-x1);
  shape(slide,`connector-${x1}-${x2}`,'rightArrow',left,top,width,16,color,'none',0);
}

// 1. Cover
{
  const s=ppt.slides.add(); s.background.fill=C.bg;
  await fs.access(`${BUILD}/cover.png`);
  s.images.add({ path:`${BUILD}/cover.png`, alt:'Ilustrație conceptuală cu personalul bucătăriei pregătind un preparat; pe fundal apare un grafic discret.', fit:'cover', position:{left:690,top:0,width:590,height:720} });
  rect(s,'cover-image-shade',690,0,590,720,'#0B1420/12');
  rect(s,'cover-accent',68,86,44,4,C.mint);
  txt(s,'cover-kicker','CAMPUSCANTEEN  /  SPRINT REVIEW',68,112,550,22,11,C.mint,true);
  txt(s,'cover-title','Progresul\nsăptămânii',68,202,570,145,42,C.ink,true);
  txt(s,'cover-subtitle','Comenzi mai sigure.\nMeniuri mai ușor de gestionat',68,376,545,82,21,C.muted,false);
  rule(s,68,520,510,C.line,1);
  txt(s,'cover-stat-1','5',68,548,70,50,31,C.mint,true);
  txt(s,'cover-stat-1-label','îmbunătățiri livrate',68,603,175,25,12,C.ink,false);
  txt(s,'cover-stat-2','3',270,548,70,50,31,C.mint,true);
  txt(s,'cover-stat-2-label','arii operaționale',270,603,170,25,12,C.ink,false);
  txt(s,'cover-date','9 DEC 2026',68,674,250,20,10,C.dim,true);
  notes(s,['Prezentați cele cinci schimbări din review și legătura lor cu activitatea cantinei. Imaginea este o ilustrație conceptuală, nu o fotografie documentară.'],['Deckul furnizat: presentation.pptx.']);
}

// 2. Executive overview
{
  const s=base('Sprint / livrabile','Cinci schimbări acoperă întregul flux operațional','De la estimarea cererii la pregătirea meniului pentru o altă zi.',2);
  const rows=[
    ['01','Forecast pe preparat','Estimare totală sau filtrată după menuItemId','FORECAST'],
    ['02','Retry sigur la comenzi','Cheia persistentă previne rezervările duplicate','COMENZI'],
    ['03','Listă de așteptare','Notificare când stocul devine disponibil','STUDENȚI'],
    ['04','Stoc redus','Prag configurabil pentru personalul bucătăriei','BUCĂTĂRIE'],
    ['05','Duplicare meniu','Copierea preparatelor și stocului inițial pe altă dată','MENIURI'],
  ];
  rows.forEach((r,i)=>{const y=215+i*82; txt(s,`overview-n-${i}`,r[0],76,y,58,32,19,C.mint,true); txt(s,`overview-title-${i}`,r[1],150,y,350,28,17,C.ink,true); txt(s,`overview-desc-${i}`,r[2],510,y,510,28,14,C.muted,false); txt(s,`overview-tag-${i}`,r[3],1034,y+3,172,20,9.5,C.blue,true,'right'); if(i<4) rule(s,150,y+56,1056,C.line,1);});
  notes(s,['Folosiți acest slide ca hartă a review-ului. Fiecare schimbare primește un slide de rezultat și unul de implementare sau reguli.'],['Deckul furnizat: presentation.pptx.']);
}

// 3. Forecast per item
{
  const s=base('01 / forecast','Forecastul poate ținti un singur preparat','Parametrul menuItemId este opțional și păstrează disponibilă estimarea agregată.',3);
  label(s,'forecast-endpoint-label','Endpoint',72,225);
  txt(s,'forecast-endpoint','GET  /api/v1/menu/forecast',72,254,640,45,22,C.ink,true);
  rule(s,72,318,640,C.line,1);
  label(s,'forecast-total-label','Fără menuItemId',72,344,C.mint);
  txt(s,'forecast-total','Răspunsul rămâne agregat pentru meniul zilei.',72,373,590,62,17,C.ink,false);
  label(s,'forecast-filter-label','Cu menuItemId',72,466,C.blue);
  txt(s,'forecast-filter','API-ul estimează cererea pentru preparatul selectat.',72,495,590,62,17,C.ink,false);
  rect(s,'forecast-aside-bg',790,226,400,348,C.panel,16);
  label(s,'forecast-aside-kicker','Validare',826,264);
  txt(s,'forecast-validation','Total\nPreparat existent\nID invalid sau inexistent',826,300,330,150,20,C.ink,true);
  rule(s,826,474,326,C.line,1);
  txt(s,'forecast-test-caption','Acoperite de teste de integrare',826,495,326,32,13,C.muted,false);
  txt(s,'forecast-pr','PR #62  /  forecast per preparat',72,590,800,22,11,C.dim,false);
  notes(s,['Evidențiați faptul că parametrul extinde API-ul existent. Nu schimbați interpretarea modului fără filtru.'],['Deckul furnizat: slide-urile 3–4.']);
}

// 4. Forecast implementation flow
{
  const s=base('01 / forecast · implementare','Filtrul urmărește preparatul până în calcul','Aceeași interogare susține atât seria totală, cât și istoricul unui singur fel.',4);
  const xs=[74,360,646,932];
  step(s,'forecast-flow-1','01','Parametri','Interval, model și ID de preparat sunt validați.',xs[0],250,230);
  step(s,'forecast-flow-2','02','Istoric','Datele sunt grupate pe zile pentru seria cerută.',xs[1],250,230);
  step(s,'forecast-flow-3','03','Calcul','Se selectează metoda de forecast disponibilă.',xs[2],250,230);
  step(s,'forecast-flow-4','04','Răspuns','API-ul întoarce zilele estimate și modelul ales.',xs[3],250,250);
  connector(s,300,297,344); connector(s,586,297,630); connector(s,872,297,916);
  rect(s,'forecast-contract',74,474,1116,84,C.panel,12);
  txt(s,'forecast-contract-label','CONTRACT API',98,496,178,20,10,C.mint,true);
  txt(s,'forecast-contract-copy','menuItemId lipsește: forecast total.  menuItemId este valid: forecast per preparat.',280,490,870,48,15,C.ink,false);
  notes(s,['Descrieți fluxul din slide-ul sursă, fără a confunda suportul pentru filtrare cu o alegere implicită a modelului.'],['Deckul furnizat: slide-ul 4.']);
}

// 5. Idempotency concept
{
  const s=base('02 / comenzi','Un retry returnează comanda inițială','Idempotency-Key face sigură repetarea unei cereri POST atunci când răspunsul întârzie sau se pierde.',5);
  const colX=[76,438,800];
  step(s,'idem-flow-1','01','Cerere','POST /api/v1/orders\nIdempotency-Key: …',colX[0],255,280);
  step(s,'idem-flow-2','02','Verificare','Cheia, studentul și amprenta cererii sunt persistate.',colX[1],255,280);
  step(s,'idem-flow-3','03','Rezultat','La retry identic, API-ul întoarce comanda existentă.',colX[2],255,330);
  connector(s,350,301,420); connector(s,712,301,782);
  rule(s,76,469,1118,C.line,1);
  txt(s,'idem-outcome-label','EFECT',76,496,120,18,10,C.mint,true);
  txt(s,'idem-outcome','Porțiile se rezervă o singură dată.',218,489,760,36,19,C.ink,true);
  txt(s,'idem-pr','PR #57  /  idempotency pentru comenzi',76,582,800,22,11,C.dim,false);
  notes(s,['Explicați idempotency prin exemplul unui POST reluat: aceeași cheie și același conținut întorc comanda deja creată.'],['Deckul furnizat: slide-ul 5.']);
}

// 6. Idempotency rules
{
  const s=base('02 / comenzi · reguli','Cheia separă retry-ul legitim de conflict','API-ul verifică atât identitatea cererii, cât și conținutul ei.',6);
  const left=76,right=666,w=520;
  label(s,'idem-same-label','Cheie + payload identic',left,236,C.mint);
  txt(s,'idem-same-title','Returnează\nOrderId-ul existent',left,270,w,90,25,C.ink,true);
  txt(s,'idem-same-copy','Nu creează încă o comandă și nu rezervă din nou porțiile.',left,380,w,62,15,C.muted,false);
  rect(s,'idem-same-outcome',left,475,w,62,C.mintDark,12);
  txt(s,'idem-same-outcome-text','RETRY SIGUR',left+22,493,w-44,24,12,C.mint,true);
  rule(s,626,235,1,C.line,330);
  label(s,'idem-changed-label','Aceeași cheie, payload diferit',right,236,C.orange);
  txt(s,'idem-changed-title','Respinge cererea\ncu conflict',right,270,w,90,25,C.ink,true);
  txt(s,'idem-changed-copy','O cheie nu poate reprezenta două comenzi cu conținut diferit.',right,380,w,62,15,C.muted,false);
  rect(s,'idem-changed-outcome',right,475,w,62,'#422A27',12);
  txt(s,'idem-changed-outcome-text','CONFLICT',right+22,493,w-44,24,12,C.orange,true);
  txt(s,'idem-tests','Teste: retry identic · cereri concurente · payload diferit',76,582,1000,23,12,C.dim,false);
  notes(s,['Menționați că amprenta payloadului blochează reutilizarea aceleiași chei pentru o comandă diferită.'],['Deckul furnizat: slide-ul 6.']);
}

// 7. Waitlist lifecycle
{
  const s=base('03 / listă de așteptare','Studenții pot primi un mesaj când revine stocul','Înscrierea leagă studentul de preparatul epuizat din meniul unei anumite zile.',7);
  const xs=[78,455,832];
  step(s,'wait-flow-1','01','Stoc epuizat','Studentul cere să fie anunțat pentru preparat.',xs[0],252,300);
  step(s,'wait-flow-2','02','Stoc disponibil','Anularea sau actualizarea adaugă porții.',xs[1],252,300);
  step(s,'wait-flow-3','03','Notificare','Serviciul trimite email celor înscriși.',xs[2],252,340);
  connector(s,381,300,438); connector(s,758,300,815);
  rule(s,78,466,1110,C.line,1);
  txt(s,'wait-join-endpoint','POST /api/v1/waitlist',78,493,400,31,17,C.ink,true);
  txt(s,'wait-leave-endpoint','DELETE /api/v1/waitlist',630,493,420,31,17,C.ink,true);
  txt(s,'wait-pr','PR #61  /  înscriere, retragere și notificare',78,583,850,22,11,C.dim,false);
  notes(s,['Prezentați ciclul complet: înscriere, revenirea stocului și notificarea. E-mailul depinde de configurarea serviciului de email.'],['Deckul furnizat: slide-ul 7.']);
}

// 8. Waitlist validation
{
  const s=base('03 / listă de așteptare · reguli','Înscrierea depinde de stocul disponibil','API-ul validează intrarea exactă din meniul zilei și previne înscrierile redundante.',8);
  const items=[
    ['01','Intrare validă','Preparatul trebuie să existe în meniul indicat.'],
    ['02','Stoc epuizat','AvailableStock trebuie să fie 0 pentru înscriere.'],
    ['03','Fără duplicate','Studentul nu intră de două ori pe aceeași listă.'],
    ['04','Retragere','DELETE elimină cererea studentului.'],
  ];
  items.forEach((r,i)=>{const x=i%2?666:78,y=i<2?248:428; txt(s,`wait-rule-n-${i}`,r[0],x,y,48,30,17,C.mint,true); txt(s,`wait-rule-title-${i}`,r[1],x+58,y,460,26,17,C.ink,true); txt(s,`wait-rule-copy-${i}`,r[2],x+58,y+38,480,49,13.5,C.muted,false); if(i%2===0) rule(s,x,y+111,500,C.line,1);});
  txt(s,'wait-testline','Teste: stoc zero · stoc disponibil · duplicat · retragere',78,583,1000,22,12,C.dim,false);
  notes(s,['Explicați că lista este legată de intrarea preparatului pentru o dată anume, nu doar de preparatul generic.'],['Deckul furnizat: slide-ul 8.']);
}

// 9. Low stock feature
{
  const s=base('04 / operațiuni bucătărie','Lista de stoc redus arată ce trebuie urmărit','Pragul se configurează în aplicație; endpointul este protejat pentru rolul KitchenStaff.',9);
  txt(s,'lowstock-number','10',78,240,220,130,82,C.mint,true);
  txt(s,'lowstock-number-label','porții, valoare implicită',82,370,350,30,15,C.muted,false);
  rule(s,82,423,475,C.line,1);
  txt(s,'lowstock-setting','Kitchen:LowStockThreshold',82,449,470,27,15,C.ink,true);
  txt(s,'lowstock-path','GET  /api/v1/kitchen/stock/low?date=…',620,253,570,58,19,C.ink,true);
  label(s,'lowstock-response-label','Câmpuri utile',620,352);
  bulletLine(s,'lowstock-item','Numele preparatului',620,383,500,14);
  bulletLine(s,'lowstock-count','Porțiile disponibile',620,429,500,14);
  bulletLine(s,'lowstock-sort','Stoc crescător, apoi nume',620,475,500,14);
  rect(s,'lowstock-security',620,547,570,45,C.panel,8);
  txt(s,'lowstock-security-text','Acces doar pentru personalul bucătăriei',638,560,530,20,12,C.blue,true);
  notes(s,['Valoarea 10 este pragul implicit raportat în deckul sursă; configurația permite schimbarea lui fără modificarea codului.'],['Deckul furnizat: slide-ul 9.']);
}

// 10. Low stock implementation
{
  const s=base('04 / operațiuni bucătărie · implementare','Răspunsul API corespunde direct listei din bucătărie','Filtrarea și sortarea au loc înainte ca datele să ajungă în interfață.',10);
  const xs=[78,355,632,909];
  step(s,'stock-flow-1','01','Acces','Ruta verifică rolul KitchenStaff.',xs[0],255,235);
  step(s,'stock-flow-2','02','Configurare','Citește pragul și data cerută.',xs[1],255,235);
  step(s,'stock-flow-3','03','Filtrare','Păstrează AvailableStock sub prag.',xs[2],255,235);
  step(s,'stock-flow-4','04','Sortare','Stoc crescător, apoi nume.',xs[3],255,255);
  connector(s,318,302,339); connector(s,595,302,616); connector(s,872,302,893);
  rule(s,78,477,1110,C.line,1);
  txt(s,'stock-validation','Validări testate',78,505,220,24,15,C.ink,true);
  txt(s,'stock-validation-copy','Prag invalid  ·  zi fără rezultate  ·  listă cu stoc redus',345,505,810,26,14,C.muted,false);
  notes(s,['Subliniați că proiecția API conține câmpurile necesare UI-ului, fără să expună entitățile complete.'],['Deckul furnizat: slide-ul 10.']);
}

// 11. Duplicate menu overview
{
  const s=base('05 / meniuri','Duplicarea pregătește meniul ca draft pentru altă zi','Personalul poate verifica meniul copiat înainte să îl publice.',11);
  const xs=[78,355,632,909];
  step(s,'dup-flow-1','01','Alege sursa','Meniul existent.',xs[0],250,235);
  step(s,'dup-flow-2','02','Alege data','Data nouă obligatorie.',xs[1],250,235);
  step(s,'dup-flow-3','03','Copiază','Cutoff, preparate și stoc inițial.',xs[2],250,235);
  step(s,'dup-flow-4','04','Verifică','Draft nepublicat, gata de editare.',xs[3],250,255);
  connector(s,318,297,339); connector(s,595,297,616); connector(s,872,297,893);
  rect(s,'dup-endpoint-bg',78,465,1110,72,C.panel,10);
  txt(s,'dup-endpoint','POST  /api/v1/daily-menus/{id}/duplicate',100,486,1045,28,18,C.ink,true);
  txt(s,'dup-conflict','Data deja ocupată întoarce conflict.',78,566,800,25,14,C.orange,false);
  notes(s,['Arătați pașii pe care îi urmează personalul după duplicare: alegerea sursei și datei, apoi verificarea draftului.'],['Deckul furnizat: slide-ul 11.']);
}

// 12. Duplicate menu details and migration state
{
  const s=base('05 / meniuri · detalii','Se copiază configurația, nu istoricul comenzilor','Meniul nou păstrează setările inițiale și începe fără rezervări.',12);
  label(s,'dup-copy-label','Se copiază',78,238,C.mint);
  bulletLine(s,'dup-cutoff','Ora limită pentru comenzi',78,273,470,14.5);
  bulletLine(s,'dup-dishes','Preparatele din meniu',78,323,470,14.5);
  bulletLine(s,'dup-stock','Stocul inițial configurat',78,373,470,14.5);
  label(s,'dup-no-copy-label','Nu se copiază',666,238,C.orange);
  bulletLine(s,'dup-orders','Comenzile vechi',666,273,480,14.5);
  bulletLine(s,'dup-reserved','Porțiile deja rezervate',666,323,480,14.5);
  rule(s,78,439,1110,C.line,1);
  txt(s,'dup-unique-title','Unicitate pe dată',78,468,300,26,16,C.ink,true);
  txt(s,'dup-unique-copy','Migrarea cu index unic pentru DailyMenus.Date există în workspace-ul curent.',390,468,770,50,14,C.muted,false);
  txt(s,'dup-testline','Teste: sursă inexistentă · dată invalidă · dată ocupată · conținut copiat',78,562,1080,26,12,C.dim,false);
  notes(s,['Migrarea 20261209203000_EnforceUniqueDailyMenuDate este prezentă în workspace. Acest deck nu afirmă că modificarea a fost integrată în main ori aplicată într-un mediu de producție.'],['CampusCanteen.Api/Infrastructure/Persistence/Migrations/20261209203000_EnforceUniqueDailyMenuDate.cs.','Deckul furnizat: slide-urile 12–13.']);
}

// 13. Close
{
  const s=base('Rezumat','Schimbările susțin planificarea și operarea cantinei','Review-ul acoperă estimarea cererii, fiabilitatea comenzilor și pregătirea meniului.',13);
  const rows=[
    ['PLANIFICARE','Forecast total sau per preparat'],
    ['FIABILITATE','Retry idempotent și listă de așteptare'],
    ['BUCĂTĂRIE','Stoc redus și duplicarea meniului'],
  ];
  rows.forEach((r,i)=>{const y=236+i*76; txt(s,`close-label-${i}`,r[0],78,y,210,25,10.5,C.mint,true); txt(s,`close-copy-${i}`,r[1],315,y-2,780,32,19,C.ink,true); rule(s,78,y+45,1110,C.line,1);});
  rect(s,'close-test-bg',78,486,1110,91,C.panel,12);
  txt(s,'close-test-number','829',100,505,150,45,30,C.mint,true);
  txt(s,'close-test-label','teste backend trecute, conform materialului inițial',260,514,850,32,15,C.ink,false);
  txt(s,'close-test-caveat','Rezultatul din deckul sursă includea modificări locale neintegrate.',100,553,1000,18,10.5,C.muted,false);
  notes(s,['Încheiați cu aria acoperită de sprint. Cifra de 829 de teste provine din deckul sursă și nu a fost rerulată pentru această versiune.'],['Deckul furnizat: slide-ul 13.']);
}

await fs.mkdir(BUILD,{recursive:true});
await fs.mkdir(OUTPUT_DIR,{recursive:true});
const draft=`${BUILD}/candidate.pptx`;
const deck=await PresentationFile.exportPptx(ppt);
await deck.save(draft);
for (const [i,slide] of ppt.slides.items.entries()) {
  const png=await ppt.export({slide,format:'png',scale:1});
  await fs.writeFile(`${BUILD}/final-slide-${String(i+1).padStart(2,'0')}.png`,new Uint8Array(await png.arrayBuffer()));
}
const montage=await ppt.export({format:'webp',montage:true,scale:0.3});
await fs.writeFile(`${BUILD}/final-montage.webp`,new Uint8Array(await montage.arrayBuffer()));
const expectedSlideSizeEmu='12192000,6858000';
const result=await finalizePresentation({
  requestedContentSlideCount:12,
  workspaceDir:ROOT,
  candidatePath:draft,
  finalPath:FINAL,
  pythonExecutable:'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1208-852-0_26.1208.852.0_x64__3k8sg7r9htsxt/dependencies/python/python.exe',
  integrityValidatorPath:'C:/Users/casan/.codex/plugins/cache/openai-primary-runtime/presentations/26.1208.11412/skills/Presentations/container_tools/inspect_presentation_package_integrity.py',
  layoutValidatorPath:'C:/Users/casan/.codex/plugins/cache/openai-primary-runtime/presentations/26.1208.11412/skills/Presentations/container_tools/inspect_presentation_layout_geometry.py',
  layoutArgs:['--expected-slide-size-emu',expectedSlideSizeEmu,'--cover-role','cover','--validate-bullet-geometry'],
  fontPolicy:{basis:'design',families:[FONT]},
  verifyArtifactToolImport:true,
  receiptPath:`${BUILD}/CampusCanteen-Sprint-Review-Pro.validation.json`,
});
console.log(JSON.stringify({finalPath:FINAL,slides:ppt.slides.items.length,finalized:result},null,2));
