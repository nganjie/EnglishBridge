// Reflet des DTO du projet EnglishBridge.Models : propriétés en snake_case, comme le JSON de l'API.

export interface ApiResponse<T = unknown> {
  success: boolean;
  error_code: string | null;
  error: string | null;
  message: string | null;
  details?: unknown;
  data?: T | null;
}

export interface HealthDto {
  status: 'healthy' | 'unhealthy';
  database: boolean;
}
