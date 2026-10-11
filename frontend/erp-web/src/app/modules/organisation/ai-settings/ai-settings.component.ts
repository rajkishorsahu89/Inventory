import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AiFeatureService } from '../../../core/ai-report/ai-feature.service';
import { AiReportRegistry } from '../../../core/ai-report/ai-report.registry';
import { AiReportProvider } from '../../../core/ai-report/ai-report.types';
import { ToastService } from '../../../core/toast/toast.service';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { AiSettingsService } from './ai-settings.service';

@Component({
  selector: 'app-ai-settings',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './ai-settings.component.html',
})
export class AiSettingsComponent implements OnInit {
  private readonly aiSettingsService = inject(AiSettingsService);
  private readonly aiFeature = inject(AiFeatureService);
  private readonly registry = inject(AiReportRegistry);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  aiEnabled = signal(false);

  // All registered AI providers (one per module)
  readonly providers: AiReportProvider[] = this.registry.getAll();

  // Map of moduleId -> enabled state
  readonly moduleToggles = signal<Record<string, boolean>>({});

  readonly allModulesEnabled = computed(() => {
    const t = this.moduleToggles();
    return this.providers.every((p) => t[p.moduleId] !== false);
  });

  async ngOnInit(): Promise<void> {
    try {
      const settings = await this.aiSettingsService.get();
      this.aiEnabled.set(settings.aiEnabled);

      // Build initial module toggle state
      // Empty enabledModules from API = all modules enabled
      const enabled = settings.enabledModules ?? [];
      const toggles: Record<string, boolean> = {};
      for (const p of this.providers) {
        toggles[p.moduleId] = enabled.length === 0 || enabled.includes(p.moduleId);
      }
      this.moduleToggles.set(toggles);
    } finally {
      this.loading.set(false);
    }
  }

  toggleModule(moduleId: string, on: boolean): void {
    this.moduleToggles.update((t) => ({ ...t, [moduleId]: on }));
  }

  toggleAllModules(on: boolean): void {
    const toggles: Record<string, boolean> = {};
    for (const p of this.providers) toggles[p.moduleId] = on;
    this.moduleToggles.set(toggles);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    try {
      const toggles = this.moduleToggles();
      const enabledModules = this.providers
        .filter((p) => toggles[p.moduleId] !== false)
        .map((p) => p.moduleId);

      // Always save the explicit list so the API response reflects the actual state
      const modulesToSave = enabledModules;

      await this.aiSettingsService.update({ aiEnabled: this.aiEnabled(), enabledModules: modulesToSave });
      await this.aiFeature.load();
      this.toast.success('AI settings saved.');
    } catch {
      this.toast.error('Could not save AI settings — try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
