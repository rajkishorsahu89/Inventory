import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/theme/theme.service';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { MODULE_TONE_TINT_CLASSES, MODULES } from '../../core/modules/module-registry';

type BillingPeriod = 'monthly' | 'yearly';

interface ComingSoonModule {
  icon: IconName;
  title: string;
}

const COMING_SOON_MODULES: ComingSoonModule[] = [
  { icon: 'building', title: 'Assets' },
  { icon: 'settings', title: 'Manufacturing' },
  { icon: 'file-text', title: 'Buying' },
  { icon: 'clipboard-list', title: 'Selling' },
  { icon: 'inbox', title: 'Stock' },
  { icon: 'shield-check', title: 'Quality' },
];

const MODULE_DESCRIPTIONS: Record<string, string> = {
  HR: 'Employees, attendance, leave, org chart, performance reviews, onboarding checklists, and a full recruitment pipeline with a public careers page.',
  PAYROLL: 'Salary structures, tax slabs, and payroll runs — calculated and filed without a spreadsheet in sight.',
  BENEFITS: 'Provident fund enrollment and contribution tracking, tied directly to each employee record.',
  CRM: 'Leads, contacts, and opportunities — the pipeline that turns interest into revenue.',
};

interface PlatformHighlight {
  icon: IconName;
  title: string;
  description: string;
}

const PLATFORM_HIGHLIGHTS: PlatformHighlight[] = [
  {
    icon: 'shield-check',
    title: 'Multi-tenant by design',
    description: 'Every record is tenant-isolated at the query level — your data never crosses org boundaries, enforced in code, not convention.',
  },
  {
    icon: 'user-circle',
    title: 'Role-based permissions',
    description: 'Fine-grained, per-module permissions with a real Role Permissions screen — grant exactly what each teammate needs, nothing more.',
  },
  {
    icon: 'briefcase',
    title: 'Self-service built in',
    description: 'Employees check in, request leave, track goals, and view payslips themselves — without filing a ticket with HR.',
  },
  {
    icon: 'clipboard-list',
    title: 'Hiring, not just headcount',
    description: 'A public careers page, resume uploads, and a real pipeline — from open posting to hired employee, in one system.',
  },
];

interface Testimonial {
  quote: string;
  name: string;
  role: string;
}

const TESTIMONIALS: Testimonial[] = [
  {
    quote: 'We went from three disconnected spreadsheets to one system in an afternoon. The permission model alone saved us a security review.',
    name: 'Head of People',
    role: 'Series B SaaS company',
  },
  {
    quote: 'The self-service portal cut our HR inbox volume in half. Employees just check their own leave balance now.',
    name: 'HR Operations Lead',
    role: 'Growing services firm',
  },
  {
    quote: 'Turning on Payroll and CRM as modules — not a separate contract, not a separate login — is exactly what we needed.',
    name: 'Founder & CEO',
    role: 'Early-stage startup',
  },
];

export interface PricingPlan {
  name: string;
  tagline: string;
  monthlyPrice: number | null;
  yearlyPrice: number | null;
  highlight: boolean;
  cta: string;
  ctaLink: string;
  features: string[];
}

export const PRICING_PLANS: PricingPlan[] = [
  {
    name: 'Starter',
    tagline: 'For small teams getting organised',
    monthlyPrice: 1499,
    yearlyPrice: 1199,
    highlight: false,
    cta: 'Start free trial',
    ctaLink: '/signup',
    features: [
      'Up to 25 employees',
      'HR, Attendance & Leave',
      'Employee self-service',
      'Recruitment pipeline',
      'Role-based permissions',
    ],
  },
  {
    name: 'Growth',
    tagline: 'For companies scaling their people ops',
    monthlyPrice: 3499,
    yearlyPrice: 2799,
    highlight: true,
    cta: 'Start free trial',
    ctaLink: '/signup',
    features: [
      'Up to 100 employees',
      'Everything in Starter',
      'Payroll runs & tax slabs',
      'Benefits (PF / ESI)',
      'Performance reviews',
      'Org chart & surveys',
    ],
  },
  {
    name: 'Enterprise',
    tagline: 'For large orgs that need everything',
    monthlyPrice: null,
    yearlyPrice: null,
    highlight: false,
    cta: 'Talk to us',
    ctaLink: 'mailto:hello@stackkitlabs.com',
    features: [
      'Unlimited employees',
      'Everything in Growth',
      'CRM module',
      'Custom integrations',
      'SSO & advanced audit log',
      'Dedicated support',
    ],
  },
];

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [DecimalPipe, RouterLink, BrandLogoComponent, ButtonComponent, IconComponent, OrgCurrencyPipe],
  templateUrl: './landing.component.html',
})
export class LandingComponent {
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);

  readonly modules = MODULES;
  readonly moduleDescriptions = MODULE_DESCRIPTIONS;
  readonly tintClasses = MODULE_TONE_TINT_CLASSES;
  readonly comingSoonModules = COMING_SOON_MODULES;
  readonly highlights = PLATFORM_HIGHLIGHTS;
  readonly testimonials = TESTIMONIALS;
  readonly pricingPlans = PRICING_PLANS;

  billingPeriod = signal<BillingPeriod>('monthly');

  priceFor(plan: PricingPlan): number | null {
    return this.billingPeriod() === 'yearly' ? plan.yearlyPrice : plan.monthlyPrice;
  }
}
