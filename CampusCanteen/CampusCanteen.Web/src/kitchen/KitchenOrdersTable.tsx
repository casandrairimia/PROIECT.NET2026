import type { KitchenAction, KitchenOrder } from "../api/kitchen";
import type { ActionFeedback } from "./kitchenFormat";
import { KitchenOrderRow } from "./KitchenOrderRow";

interface KitchenOrdersTableProps {
  orders: KitchenOrder[];
  expanded: ReadonlySet<string>;
  busy: { orderId: string; action: KitchenAction } | null;
  feedback: ActionFeedback | null;
  onToggle: (orderId: string) => void;
  onAction: (order: KitchenOrder, action: KitchenAction) => void;
}

export function KitchenOrdersTable({ orders, expanded, busy, feedback, onToggle, onAction }: KitchenOrdersTableProps) {
  return (
    <div className="kitchen-table-wrap">
      <table className="kitchen-order-table">
        <thead>
          <tr>
            <th scope="col">Comanda</th>
            <th scope="col">Ora</th>
            <th scope="col" className="kitchen-col-dishes">Preparate</th>
            <th scope="col" className="kitchen-col-num">Porții</th>
            <th scope="col">Status</th>
          </tr>
        </thead>
        {orders.map((order) => (
          <KitchenOrderRow
            key={order.id}
            order={order}
            isOpen={expanded.has(order.id)}
            busyAction={busy?.orderId === order.id ? busy.action : null}
            feedback={feedback?.orderId === order.id ? feedback : null}
            onToggle={() => onToggle(order.id)}
            onAction={(action) => onAction(order, action)}
          />
        ))}
      </table>
    </div>
  );
}
