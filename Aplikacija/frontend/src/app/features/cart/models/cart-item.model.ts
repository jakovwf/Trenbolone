export type CartItem = {
  id: number;
  type: 'product' | 'membership';
  name: string;
  price: number;
  stockQuantity?: number;
  imageUrl?: string;
  quantity: number;
};
