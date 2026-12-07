export type Product = {
  id: number;
  name: string;
  slug: string;
  price: number;
  stockQuantity: number;
  imageUrl: string;
  isActive: boolean;
  categoryName?: string;
  description? : string;
  isNew: boolean;
  sale: number;
};

export type ProductCategory = {
  id: number;
  name: string;
  slug: string;
  isDeleted: boolean;
};

export type ProductFilters = {
  searchTerm?: string;
  categoryId?: number;
  minPrice?: number;
  maxPrice?: number;
  onSale?: boolean;
  isNew?: boolean;
  sortBy?: 'name' | 'price' | 'sale' | 'newest';
  sortDirection?: 'asc' | 'desc';
};

export type PagedResponse<T> = {
  data: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  activeCount?: number;
  lowStockCount?: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
};
