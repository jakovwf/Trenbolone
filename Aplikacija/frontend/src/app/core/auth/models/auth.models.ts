import { User } from './user.model';

export type LoginRequest = {
  usernameOrEmail: string;
  password: string;
};

export type AuthResponse = {
  accessToken: string;
  user: User;
};

export type RefreshResponse = {
  accessToken: string;
};
