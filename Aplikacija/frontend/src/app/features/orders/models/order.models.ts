export const DeliveryType = {
  HomeDelivery: 0,
  GymPickup: 1,
} as const;

export type DeliveryType = typeof DeliveryType[keyof typeof DeliveryType];

export type CreateOrderItemDto = {
  productId: number | null;
  membershipId: number | null;
  quantity: number;
};

export type CreateOrderDto = {
  userId: number;
  orderItems: CreateOrderItemDto[];
  deliveryType: DeliveryType;
  paymentMethod: 'Stripe';
};

export type OrderItemResponse = {
  id: number;
  productId: number | null;
  productName: string | null;
  membershipId: number | null;
  membershipName: string | null;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
};

export type OrderResponse = {
  id: number;
  orderNumber: string;
  userId: number;
  userName: string | null;
  orderItems: OrderItemResponse[];
  orderStatus: string;
  deliveryType: string;
  paymentMethod: string | null;
  totalPrice: number;
  createdAt: string;
};
