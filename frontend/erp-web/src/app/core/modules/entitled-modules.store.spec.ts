import { TestBed } from '@angular/core/testing';
import { EntitlementService } from '../organisation/entitlement.service';
import { EntitledModulesStore } from './entitled-modules.store';

function setup(entitlementServiceStub: Partial<EntitlementService>): EntitledModulesStore {
  TestBed.configureTestingModule({
    providers: [{ provide: EntitlementService, useValue: entitlementServiceStub }],
  });
  return TestBed.inject(EntitledModulesStore);
}

describe('EntitledModulesStore', () => {
  it('loads modules and exposes only the entitled ones', async () => {
    const store = setup({ getActiveModules: () => Promise.resolve(['HR', 'PAYROLL']) });

    await store.ensureLoaded();

    const codes = store.modules().map((m) => m.code);
    expect(codes).toContain('HR');
    expect(codes).toContain('PAYROLL');
    expect(codes).not.toContain('CRM');
  });

  // Regression test for a real bug fixed this session: loaded.set(true) used to sit
  // in a `finally` block, so a transient fetch failure permanently cached an empty
  // module list for the rest of the session with no retry and no visible error.
  it('does not cache a failed fetch as loaded, so a later retry can succeed', async () => {
    let callCount = 0;
    const store = setup({
      getActiveModules: () => {
        callCount++;
        return callCount === 1 ? Promise.reject(new Error('network error')) : Promise.resolve(['HR']);
      },
    });

    await expect(store.ensureLoaded()).rejects.toThrow('network error');
    expect(store.modules()).toEqual([]);

    await store.ensureLoaded();

    expect(store.modules().map((m) => m.code)).toContain('HR');
    expect(callCount).toBe(2);
  });

  it('does not refetch once already loaded', async () => {
    let callCount = 0;
    const store = setup({
      getActiveModules: () => {
        callCount++;
        return Promise.resolve(['HR']);
      },
    });

    await store.ensureLoaded();
    await store.ensureLoaded();

    expect(callCount).toBe(1);
  });

  it('only fetches once for concurrent callers', async () => {
    let callCount = 0;
    const store = setup({
      getActiveModules: () => {
        callCount++;
        return Promise.resolve(['CRM']);
      },
    });

    await Promise.all([store.ensureLoaded(), store.ensureLoaded()]);

    expect(callCount).toBe(1);
  });
});
