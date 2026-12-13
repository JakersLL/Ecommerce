// El servidor calcula precios y total; solo enviamos producto y cantidad.
export interface CreateOrderRequest {
  details: CreateOrderDetailRequest[];
  paymentMethod: string;   // por ahora solo 'ContraEntrega'
  deliveryName: string;
  deliveryPhone: string;
  deliveryAddress: string;
  notes: string | null;
}
export interface CreateOrderDetailRequest {
  productId: number;
  quantity: number;
}
export interface CreateOrderResponse {
  orderId: number;
  receiptQueued: boolean; // true si el servidor puso en cola el recibo por correo
}
export interface GetOrderResponse {
  orderId: number;
  date: string;
  totalAmount: number;
  customerName: string;
  paymentMethod: string;
  status: string;
  deliveryName: string | null;
  deliveryPhone: string | null;
  deliveryAddress: string | null;
  notes: string | null;
  details: GetOrderDetailResponse[];
}
export interface GetOrderDetailResponse {
  imageUrl: string;
  productName: string;
  quantity: number;
  total: number;
}
