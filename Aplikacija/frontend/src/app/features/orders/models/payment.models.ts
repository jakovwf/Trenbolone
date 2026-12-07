export type CreatePaymentIntentDto = {
  orderId: number;
};

export type PaymentIntentResponse = {
  clientSecret: string;
  paymentIntentId: string;
  amountRsd: number;
  amountEur: number;
  currency: string;
};

export type PaymentConfirmResponse = {
  message: string;
};
