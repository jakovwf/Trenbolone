import { UserRole } from '../../auth/models/user.model';

export type DashboardNavItem = {
  label: string;
  route: string;
  icon: string;
  roles: UserRole[];
};
