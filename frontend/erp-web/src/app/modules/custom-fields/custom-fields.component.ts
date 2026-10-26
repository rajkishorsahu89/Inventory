import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CustomFieldsService, CustomFieldDefinition, CreateDefinitionRequest } from './custom-fields.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-custom-fields',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './custom-fields.component.html',
})
export class CustomFieldsComponent implements OnInit {
  private svc = inject(CustomFieldsService);
  definitions = signal<CustomFieldDefinition[]>([]);
  loading = signal(true);
  showModal = false;
  saving = signal(false);
  editId: string | null = null;
  entityFilter = '';
  form: CreateDefinitionRequest = { entityType: '', fieldName: '', label: '', fieldType: 'Text', isRequired: false, options: null, displayOrder: 0 };

  entityTypes = ['Contact', 'Lead', 'Deal', 'Product', 'SalesOrder', 'PurchaseOrder', 'Customer', 'Vendor'];

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.definitions.set(await this.svc.getDefinitions(this.entityFilter || undefined)); }
    finally { this.loading.set(false); }
  }
  openNew() {
    this.editId = null;
    this.form = { entityType: this.entityFilter || 'Contact', fieldName: '', label: '', fieldType: 'Text', isRequired: false, options: null, displayOrder: 0 };
    this.showModal = true;
  }
  openEdit(d: CustomFieldDefinition) {
    this.editId = d.id;
    this.form = { entityType: d.entityType, fieldName: d.fieldName, label: d.label, fieldType: d.fieldType, isRequired: d.isRequired, options: d.options, displayOrder: d.displayOrder };
    this.showModal = true;
  }
  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.updateDefinition(this.editId, this.form);
      else await this.svc.createDefinition(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }
  async toggle(id: string) { await this.svc.toggleDefinition(id); await this.load(); }
  async remove(id: string) { if (confirm('Delete field?')) { await this.svc.deleteDefinition(id); await this.load(); } }
}
