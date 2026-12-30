import type { ReactNode } from 'react';
import type { AuthenticatedUser } from '@shared/auth/authContext';

export class StudentProfile {
  readonly sub: string;
  readonly name: string;
  readonly email: string;

  constructor(params: { sub: string; name: string; email: string }) {
    this.sub = params.sub;
    this.name = params.name;
    this.email = params.email;
  }

  static fromAuthenticatedUser(user: AuthenticatedUser): StudentProfile {
    return new StudentProfile({
      sub: user.sub,
      name: user.name,
      email: user.email,
    });
  }

  initials(): string {
    const parts = this.name
      .trim()
      .split(/\s+/)
      .filter(Boolean);

    if (parts.length === 0) {
      return 'EP';
    }
    if (parts.length === 1) {
      return parts[0].slice(0, 2).toUpperCase();
    }
    return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
  }

  renderAvatar(size: 'sm' | 'md' | 'lg' = 'md'): ReactNode {
    const sizeClasses: Record<'sm' | 'md' | 'lg', string> = {
      sm: 'h-9 w-9 text-xs',
      md: 'h-12 w-12 text-sm',
      lg: 'h-16 w-16 text-lg',
    };

    return (
      <div
        aria-label={`Avatar de ${this.name}`}
        className={`inline-flex shrink-0 items-center justify-center rounded-full bg-notebook-accent/15 font-bold text-notebook-accent ring-2 ring-notebook-accent/30 ${sizeClasses[size]}`}
      >
        {this.initials()}
      </div>
    );
  }
}
