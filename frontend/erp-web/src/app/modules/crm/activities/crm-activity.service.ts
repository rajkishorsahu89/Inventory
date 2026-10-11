import { Injectable, inject } from '@angular/core';
import { Contact, ContactService, LogContactActivityRequest } from '../contacts/contact.service';
import { Lead, LeadService, LogLeadActivityRequest } from '../leads/lead.service';
import { LogActivityRequest, Opportunity, OpportunityService } from '../opportunities/opportunity.service';

export interface CrmActivity {
  id: string;
  entityType: 'lead' | 'opportunity' | 'contact';
  entityId: string;
  entityName: string;
  type: string;
  notes: string;
  subject: string | null;
  occurredAt: string;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class CrmActivityService {
  private readonly leadService = inject(LeadService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);

  async getAll(leads: Lead[], opportunities: Opportunity[], contacts: Contact[] = []): Promise<CrmActivity[]> {
    const [leadResults, oppResults, contactResults] = await Promise.all([
      Promise.allSettled(
        leads.map(async (l) => {
          const acts = await this.leadService.getActivities(l.id);
          return acts.map((a): CrmActivity => ({
            id: `lead-${a.id}`,
            entityType: 'lead',
            entityId: l.id,
            entityName: `${l.firstName} ${l.lastName}`,
            type: a.type,
            notes: a.notes,
            subject: a.subject,
            occurredAt: a.occurredAt,
            createdAt: a.createdAt,
          }));
        }),
      ),
      Promise.allSettled(
        opportunities.map(async (o) => {
          const acts = await this.opportunityService.getActivities(o.id);
          return acts.map((a): CrmActivity => ({
            id: `opp-${a.id}`,
            entityType: 'opportunity',
            entityId: o.id,
            entityName: o.title,
            type: a.type,
            notes: a.notes,
            subject: null,
            occurredAt: a.occurredAt,
            createdAt: a.createdAt,
          }));
        }),
      ),
      Promise.allSettled(
        contacts.map(async (c) => {
          const acts = await this.contactService.getActivities(c.id);
          return acts.filter((a) => a.type !== 'Note').map((a): CrmActivity => ({
            id: `contact-${a.id}`,
            entityType: 'contact',
            entityId: c.id,
            entityName: `${c.firstName} ${c.lastName}`,
            type: a.type,
            notes: a.notes,
            subject: a.subject,
            occurredAt: a.occurredAt,
            createdAt: a.createdAt,
          }));
        }),
      ),
    ]);

    const all: CrmActivity[] = [];
    for (const r of [...leadResults, ...oppResults, ...contactResults]) {
      if (r.status === 'fulfilled') all.push(...r.value);
    }
    return all.sort((a, b) => new Date(b.occurredAt).getTime() - new Date(a.occurredAt).getTime());
  }

  logForLead(leadId: string, req: LogLeadActivityRequest): Promise<string> {
    return this.leadService.logActivity(leadId, req);
  }

  logForOpportunity(opportunityId: string, req: LogActivityRequest): Promise<string> {
    return this.opportunityService.logActivity(opportunityId, req);
  }

  logForContact(contactId: string, req: LogContactActivityRequest): Promise<string> {
    return this.contactService.logActivity(contactId, req);
  }
}
