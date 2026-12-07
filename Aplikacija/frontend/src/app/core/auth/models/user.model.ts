export type UserRole = 'Admin' | 'Korisnik' | 'Trener' | 'Radnik';
export type UserMembership = {
  start_date: string;
  end_date: string;
};
export type User = {
  id: number;
  username: string;
  email: string;
  first_name: string;
  last_name: string;
  phonenumber: string;
  adresa: string;
  profile_img_url?: string | null;
  qr_code_token?: string | null;
  type: UserRole;
  is_active: boolean;
  created_at: string;
  userMembership?: UserMembership | null; 
};
