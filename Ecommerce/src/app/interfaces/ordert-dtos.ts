// El servidor calcula precios y total; solo enviamos producto y cantidad.
export interface CreateOrderRequest {
  details: CreateOrderDetailRequest[];
}
export interface CreateOrderDetailRequest {
  productId: number;
  quantity: number;
}
export interface GetOrderResponse {
  orderId: number;
  date: string;
  totalAmount: number;
  customerName: string;
  details: GetOrderDetailResponse[];
}
export interface GetOrderDetailResponse {
  imageUrl: string;
  productName: string;
  quantity: number;
  total: number;
}
