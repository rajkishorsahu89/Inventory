import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Shift, ShiftService } from '../shifts/shift.service';
import { Employee, EmployeeService } from './employee.service';

@Component({
  selector: 'app-employee-edit-form',
  standalone: true,
  imports: [FormsModule, RouterLink, AvatarComponent, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './employee-edit-form.component.html',
})
export class EmployeeEditFormComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
  private readonly branchService = inject(BranchService);
  private readonly shiftService = inject(ShiftService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly employeeId = this.route.snapshot.paramMap.get('id')!;

  readonly breadcrumbs = [{ label: 'Employees', routerLink: '/hr/employees' }, { label: 'Edit Employee' }];

  employees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);
  designations = signal<Designation[]>([]);
  branches = signal<Branch[]>([]);
  shifts = signal<Shift[]>([]);
  loading = signal(true);
  saving = signal(false);
  uploadingPhoto = signal(false);
  error = signal('');
  hasPhoto = signal(false);
  photoUrl = computed(() =>
    this.hasPhoto() ? this.employeeService.photoUrl(this.employeeId) + '?t=' + this.photoVersion() : null,
  );
  private readonly photoVersion = signal(Date.now());
  // Server-generated and immutable (CreateEmployeeCommandHandler) — shown for
  // reference only, never part of the editable `form` below.
  employeeCode = signal('');

  form = {
    firstName: '', lastName: '', email: '', dateOfJoining: '', departmentId: '', designationId: '', branchId: '', managerId: '', shiftId: '',
    dateOfBirth: '', gender: '', maritalStatus: '', bloodGroup: '', personalPhone: '', personalEmail: '', address: '', state: '',
    emergencyContactName: '', emergencyContactRelationship: '', emergencyContactPhone: '', nationalId: '', pan: '',
    aadharNumber: '', passportNumber: '', drivingLicenseNumber: '',
    bankAccountNumber: '', bankIfscCode: '', bankAccountHolderName: '',
  };

  // Drives Professional Tax slab matching (ProfessionalTaxSlabsController) — a
  // dropdown rather than free text to cut down on typos that would otherwise
  // silently mean "no slab matches, zero PT deducted" instead of an error.
  readonly stateOptions: SelectOption[] = [
    { value: '', label: 'Not set' },
    ...[
      'Andhra Pradesh', 'Arunachal Pradesh', 'Assam', 'Bihar', 'Chhattisgarh', 'Goa', 'Gujarat', 'Haryana',
      'Himachal Pradesh', 'Jharkhand', 'Karnataka', 'Kerala', 'Madhya Pradesh', 'Maharashtra', 'Manipur',
      'Meghalaya', 'Mizoram', 'Nagaland', 'Odisha', 'Punjab', 'Rajasthan', 'Sikkim', 'Tamil Nadu', 'Telangana',
      'Tripura', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal',
      'Andaman and Nicobar Islands', 'Chandigarh', 'Dadra and Nagar Haveli and Daman and Diu', 'Delhi',
      'Jammu and Kashmir', 'Ladakh', 'Lakshadweep', 'Puducherry',
    ].map((s) => ({ value: s, label: s })),
  ];

  readonly genderOptions: SelectOption[] = [
    { value: '', label: 'Not set' },
    { value: 'Male', label: 'Male' },
    { value: 'Female', label: 'Female' },
    { value: 'Other', label: 'Other' },
    { value: 'PreferNotToSay', label: 'Prefer not to say' },
  ];

  readonly maritalStatusOptions: SelectOption[] = [
    { value: '', label: 'Not set' },
    { value: 'Single', label: 'Single' },
    { value: 'Married', label: 'Married' },
    { value: 'Divorced', label: 'Divorced' },
    { value: 'Widowed', label: 'Widowed' },
  ];

  managerOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No manager' },
    ...this.employees()
      .filter((e) => e.status === 'Active' && e.id !== this.employeeId)
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  ]);

  departmentOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No department' },
    ...this.departments().map((d) => ({ value: d.id, label: d.name })),
  ]);

  designationOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No designation' },
    ...this.designations().map((d) => ({ value: d.id, label: d.name })),
  ]);

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No branch' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  shiftOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No shift' },
    ...this.shifts().map((s) => ({ value: s.id, label: `${s.name} (${s.startTime.slice(0, 5)}–${s.endTime.slice(0, 5)})` })),
  ]);

  async ngOnInit(): Promise<void> {
    const [employee, employees, departments, designations, branches, shifts] = await Promise.all([
      this.employeeService.getById(this.employeeId),
      this.employeeService.getAll(),
      this.departmentService.getAll(),
      this.designationService.getAll(),
      this.branchService.getAll(),
      this.shiftService.getAll(),
    ]);
    this.employees.set(employees);
    this.departments.set(departments);
    this.designations.set(designations);
    this.branches.set(branches);
    this.shifts.set(shifts);
    this.employeeCode.set(employee.employeeCode);
    this.hasPhoto.set(employee.hasPhoto);
    this.form = {
      firstName: employee.firstName,
      lastName: employee.lastName,
      email: employee.email,
      dateOfJoining: employee.dateOfJoining,
      departmentId: employee.departmentId ?? '',
      designationId: employee.designationId ?? '',
      branchId: employee.branchId ?? '',
      managerId: employee.managerId ?? '',
      shiftId: employee.shiftId ?? '',
      dateOfBirth: employee.dateOfBirth ?? '',
      gender: employee.gender ?? '',
      maritalStatus: employee.maritalStatus ?? '',
      bloodGroup: employee.bloodGroup ?? '',
      personalPhone: employee.personalPhone ?? '',
      personalEmail: employee.personalEmail ?? '',
      address: employee.address ?? '',
      state: employee.state ?? '',
      emergencyContactName: employee.emergencyContactName ?? '',
      emergencyContactRelationship: employee.emergencyContactRelationship ?? '',
      emergencyContactPhone: employee.emergencyContactPhone ?? '',
      nationalId: employee.nationalId ?? '',
      pan: employee.pan ?? '',
      aadharNumber: employee.aadharNumber ?? '',
      passportNumber: employee.passportNumber ?? '',
      drivingLicenseNumber: employee.drivingLicenseNumber ?? '',
      bankAccountNumber: employee.bankAccountNumber ?? '',
      bankIfscCode: employee.bankIfscCode ?? '',
      bankAccountHolderName: employee.bankAccountHolderName ?? '',
    };
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.employeeService.update(this.employeeId, {
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        dateOfJoining: this.form.dateOfJoining,
        departmentId: this.form.departmentId || null,
        designationId: this.form.designationId || null,
        branchId: this.form.branchId || null,
        managerId: this.form.managerId || null,
      });
      await this.employeeService.assignShift(this.employeeId, this.form.shiftId || null);
      await this.employeeService.updatePersonalDetails(this.employeeId, {
        dateOfBirth: this.form.dateOfBirth || null,
        gender: this.form.gender || null,
        maritalStatus: this.form.maritalStatus || null,
        bloodGroup: this.form.bloodGroup || null,
        personalPhone: this.form.personalPhone || null,
        personalEmail: this.form.personalEmail || null,
        address: this.form.address || null,
        emergencyContactName: this.form.emergencyContactName || null,
        emergencyContactRelationship: this.form.emergencyContactRelationship || null,
        emergencyContactPhone: this.form.emergencyContactPhone || null,
        nationalId: this.form.nationalId || null,
        pan: this.form.pan || null,
        aadharNumber: this.form.aadharNumber || null,
        passportNumber: this.form.passportNumber || null,
        drivingLicenseNumber: this.form.drivingLicenseNumber || null,
        state: this.form.state || null,
        bankAccountNumber: this.form.bankAccountNumber || null,
        bankIfscCode: this.form.bankIfscCode || null,
        bankAccountHolderName: this.form.bankAccountHolderName || null,
      });
      this.toast.success('Employee updated.');
      await this.router.navigate(['/hr/employees', this.employeeId]);
    } catch {
      this.error.set('Could not save these changes — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async handlePhotoChange(event: Event): Promise<void> {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.uploadingPhoto.set(true);
    try {
      await this.employeeService.uploadPhoto(this.employeeId, file);
      this.hasPhoto.set(true);
      this.photoVersion.set(Date.now());
      this.toast.success('Photo updated.');
    } catch {
      this.toast.error('Could not upload photo — try a smaller image.');
    } finally {
      this.uploadingPhoto.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/employees', this.employeeId]);
  }
}
