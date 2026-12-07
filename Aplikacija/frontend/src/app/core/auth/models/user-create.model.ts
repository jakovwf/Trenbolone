export type UserRole = 'Admin' | 'Korisnik' | 'Trener' | 'Radnik';

export type UserCreate = {
  username: string;
  email: string;
  password: string;
  type: string;
  first_name: string;
  last_name: string;
  phonenumber: string;
  adresa: string;
};
