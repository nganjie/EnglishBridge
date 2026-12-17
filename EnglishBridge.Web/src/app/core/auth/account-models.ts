// Reflet des DTO de EnglishBridge.Models.Accounts : propriétés en snake_case, comme le JSON de l'API.
import { CefrLevel } from '../api/content-models';

export type RoleName = 'Learner' | 'Admin';

export interface ProfileDto {
  id: string;
  email: string;
  display_name: string;
  starting_level: CefrLevel;
  roles: RoleName[];
  must_change_password: boolean;
}

export interface SessionDto {
  access_token: string;
  expires_at: string;
  profile: ProfileDto;
}

export interface RegisterRequest {
  email: string;
  display_name: string;
  password: string;
  starting_level: CefrLevel;
}

export interface LoginRequest {
  email: string;
  password: string;
  remember_me: boolean;
}

export interface UpdateProfileRequest {
  display_name: string;
  starting_level: CefrLevel;
}

export interface ChangePasswordRequest {
  current_password: string;
  new_password: string;
}

export interface UserSummaryDto {
  id: string;
  email: string;
  display_name: string;
  is_admin: boolean;
  is_disabled: boolean;
  created_at: string;
  last_login_at: string | null;
}
