import { useState } from "react";
import { confirmPickupCode, verifyPickupCode, type PickupCodeSummary } from "../api/kitchen";
import { displayDishName } from "../displayDishName";
import { formatTime } from "./kitchenFormat";

interface KitchenPickupVerificationProps {
  accessToken: string;
  onConfirmed: () => void;
}

export function KitchenPickupVerification({ accessToken, onConfirmed }: KitchenPickupVerificationProps) {
  const [pickupCode, setPickupCode] = useState("");
  const [pickupSummary, setPickupSummary] = useState<PickupCodeSummary | null>(null);
  const [pickupBusy, setPickupBusy] = useState(false);
  const [pickupError, setPickupError] = useState("");
  const [pickupMessage, setPickupMessage] = useState("");

  async function verifyCode() {
    setPickupBusy(true); setPickupError(""); setPickupMessage(""); setPickupSummary(null);
    try { setPickupSummary(await verifyPickupCode(accessToken, pickupCode)); }
    catch (reason) { setPickupError(reason instanceof Error ? reason.message : "Codul nu a putut fi verificat."); }
    finally { setPickupBusy(false); }
  }

  async function confirmCode() {
    setPickupBusy(true); setPickupError(""); setPickupMessage("");
    try {
      await confirmPickupCode(accessToken, pickupCode);
      setPickupSummary(null); setPickupCode(""); setPickupMessage("Comanda a fost predată și codul a fost dezactivat.");
      onConfirmed();
    } catch (reason) { setPickupError(reason instanceof Error ? reason.message : "Predarea nu a putut fi confirmată."); }
    finally { setPickupBusy(false); }
  }

  return (
    <section className="kitchen-pickup-verify" aria-labelledby="pickup-code-heading">
      <h2 id="pickup-code-heading">Verifică ridicarea</h2>
      <p>Introdu codul de 9 cifre primit de student.</p>
      <div className="kitchen-pickup-form">
        <label htmlFor="pickup-code">Cod de ridicare</label>
        <input id="pickup-code" inputMode="numeric" autoComplete="off" maxLength={9} value={pickupCode} disabled={pickupBusy}
          onChange={(event) => { setPickupCode(event.target.value.replace(/\D/g, "")); setPickupSummary(null); }} />
        <button type="button" onClick={() => void verifyCode()} disabled={pickupBusy || pickupCode.length !== 9}>
          {pickupBusy ? "Se verifică…" : "Verifică"}
        </button>
      </div>
      {pickupError && <p role="alert" className="kitchen-error">{pickupError}</p>}
      {pickupMessage && <p role="status">{pickupMessage}</p>}
      {pickupSummary && <div className="kitchen-pickup-summary">
        <p>Comanda <strong>{pickupSummary.orderReference}</strong> · {formatTime(pickupSummary.pickupStartsAt)}–{formatTime(pickupSummary.pickupEndsAt)}</p>
        <ul>{pickupSummary.items.map((item, index) => <li key={`${item.name}-${index}`}>{displayDishName(item.name)} × {item.quantity}</li>)}</ul>
        <p>Total: <strong>{new Intl.NumberFormat("ro-RO", { style: "currency", currency: "RON" }).format(pickupSummary.totalPrice)}</strong></p>
        <button type="button" onClick={() => void confirmCode()} disabled={pickupBusy}>Confirmă predarea</button>
      </div>}
    </section>
  );
}
