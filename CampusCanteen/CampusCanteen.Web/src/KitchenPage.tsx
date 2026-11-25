interface KitchenPageProps {
  onBackToMenu: () => void;
}

export default function KitchenPage({ onBackToMenu }: KitchenPageProps) {
  return (
    <main className="kitchen-page">
      <header className="kitchen-header">
        <a className="brand" href="#meniu" onClick={(event) => { event.preventDefault(); onBackToMenu(); }}>
          <span aria-hidden="true" className="brand-mark">🍽</span>
          <span>Cantina Campus</span>
        </a>
        <button className="account-button" onClick={onBackToMenu} type="button">← Înapoi la meniu</button>
      </header>

      <section className="kitchen-content" aria-labelledby="kitchen-title">
        <div className="kitchen-eyebrow">SPAȚIU PERSONAL · BUCĂTĂRIE</div>
        <div className="kitchen-title-row">
          <div>
            <h1 id="kitchen-title">Panoul bucătăriei</h1>
            <p className="kitchen-subtitle">Comenzile organizate după intervalul de ridicare.</p>
          </div>
          <label className="kitchen-select-label" htmlFor="pickup-window">
            Interval de ridicare
            <select id="pickup-window" defaultValue="today">
              <option value="today">Astăzi · toate intervalele</option>
            </select>
          </label>
        </div>

        <div className="kitchen-summary" aria-label="Sumar comenzi">
          <article><span>Comenzi în interval</span><strong>—</strong><small>Se vor încărca din sistem</small></article>
          <article><span>De pregătit</span><strong>—</strong><small>Porții pentru comenzile active</small></article>
          <article><span>Ridicate</span><strong>—</strong><small>Status actualizat de echipă</small></article>
        </div>

        <section className="kitchen-orders-card" aria-labelledby="orders-heading">
          <div className="kitchen-orders-heading">
            <div><h2 id="orders-heading">Comenzi</h2><p>Detaliile apar aici după conectarea la API.</p></div>
            <span className="kitchen-live"><i /> Panou bucătărie</span>
          </div>
          <div className="kitchen-empty">
            <span aria-hidden="true" className="kitchen-empty-icon">⌑</span>
            <h3>Panoul este pregătit</h3>
            <p>Următorul pas este să încărcăm comenzile și statusurile din API.</p>
          </div>
        </section>
      </section>
    </main>
  );
}
