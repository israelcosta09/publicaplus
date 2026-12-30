import { useState, type ReactNode } from 'react';
import { GlobalHeader, type BreadcrumbItem } from '@shell/GlobalHeader';
import { SideMenuDrawer } from '@shell/SideMenuDrawer';

export interface NotebookSheetTemplateProps {
  breadcrumb?: BreadcrumbItem[];
  children: ReactNode;
}

export function NotebookSheetTemplate({
  breadcrumb,
  children,
}: NotebookSheetTemplateProps) {
  const [isMenuOpen, setIsMenuOpen] = useState(false);

  return (
    <div className="min-h-screen flex flex-col bg-notebook-paper text-notebook-ink">
      <GlobalHeader
        onOpenMenu={() => setIsMenuOpen(true)}
        breadcrumb={breadcrumb}
      />
      <SideMenuDrawer
        isOpen={isMenuOpen}
        onClose={() => setIsMenuOpen(false)}
      />

      <div className="flex flex-1 min-h-0">
        {/* Lateral notebook spiral */}
        <div
          aria-hidden="true"
          className="hidden sm:block w-6 shrink-0 notebook-spiral border-r border-notebook-rule/70 bg-notebook-paper"
        />

        {/* Ruled notebook sheet with red margin */}
        <main className="flex-1 notebook-sheet">
          <div className="min-h-full sm:ml-10 notebook-red-margin px-4 py-6 sm:px-8">
            <div className="mx-auto max-w-6xl">{children}</div>
          </div>
        </main>
      </div>
    </div>
  );
}
