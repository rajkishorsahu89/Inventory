import { Component, input, model } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

export interface TabItem {
  id: string;
  label: string;
  icon?: IconName;
  count?: number;
}

@Component({
  selector: 'app-tabs',
  standalone: true,
  imports: [IconComponent],
  templateUrl: './tabs.component.html',
})
export class TabsComponent {
  tabs = input.required<TabItem[]>();
  active = model.required<string>();
}
