const SERBIAN_COUNTRY_CODE = '381';
const MAX_MOBILE_DIGIT_COUNT = 9;

export function serbianMobileDigits(value: string | null | undefined): string {
  let digits = (value ?? '').replace(/\D/g, '');

  if (digits.startsWith(SERBIAN_COUNTRY_CODE)) {
    digits = digits.slice(SERBIAN_COUNTRY_CODE.length);
  }

  if (digits.startsWith('0')) {
    digits = digits.slice(1);
  }

  return digits.slice(0, MAX_MOBILE_DIGIT_COUNT);
}

export function formatSerbianMobileInput(value: string | null | undefined): string {
  const digits = serbianMobileDigits(value);
  const groups = [digits.slice(0, 2), digits.slice(2, 5), digits.slice(5, 9)];
  return groups.filter(Boolean).join(' ');
}

export function isValidSerbianMobile(value: string | null | undefined): boolean {
  return /^6\d{7,8}$/.test(serbianMobileDigits(value));
}

export function toSerbianPhoneNumber(value: string | null | undefined): string | null {
  if (!isValidSerbianMobile(value)) return null;
  return `+381 ${formatSerbianMobileInput(value)}`;
}
