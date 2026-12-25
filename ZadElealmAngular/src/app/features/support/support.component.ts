import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { ActionState } from '../../core/requests/action-state';
import { SupportApiService } from '../../core/support/support-api.service';
import { ReportType, reportTypeOptions } from '../../core/support/support.models';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';

@Component({
  selector: 'app-support',
  imports: [ReactiveFormsModule, ArabicNumberPipe],
  templateUrl: './support.component.html',
  styleUrl: './support.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupportComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly supportApi = inject(SupportApiService);
  private readonly submission = new ActionState();

  readonly reportTypes = reportTypeOptions;
  readonly isSubmitting = this.submission.isPending;
  readonly successMessage = signal('');
  readonly errorMessage = signal('');

  readonly form = this.formBuilder.nonNullable.group({
    reportType: ['Technical' as ReportType, Validators.required],
    titleOfTheIssue: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(1000)]],
  });

  submit(): void {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.successMessage.set('');
    this.errorMessage.set('');
    const value = this.form.getRawValue();
    const request = this.supportApi.createReport({
      reportType: value.reportType,
      titleOfTheIssue: value.titleOfTheIssue.trim(),
      description: value.description.trim(),
    });
    this.submission.run('submit', request, {
      success: (response) => {
        this.form.reset({ reportType: 'Technical', titleOfTheIssue: '', description: '' });
        this.successMessage.set(response.message ?? 'تم إرسال البلاغ بنجاح.');
      },
      failure: (error) => this.errorMessage.set(error.message),
    });
  }

  titleError(): string {
    const control = this.form.controls.titleOfTheIssue;
    if (!control.touched || !control.errors) return '';
    if (control.errors['required']) return 'اكتب عنوانًا مختصرًا للمشكلة.';
    if (control.errors['maxlength']) return 'العنوان يجب ألا يتجاوز ١٠٠ حرف.';
    return 'راجع عنوان المشكلة.';
  }

  descriptionError(): string {
    const control = this.form.controls.description;
    if (!control.touched || !control.errors) return '';
    if (control.errors['required']) return 'اكتب تفاصيل المشكلة.';
    if (control.errors['minlength']) return 'الوصف يجب أن يكون ١٠ أحرف على الأقل.';
    if (control.errors['maxlength']) return 'الوصف يجب ألا يتجاوز ١٬٠٠٠ حرف.';
    return 'راجع وصف المشكلة.';
  }
}
