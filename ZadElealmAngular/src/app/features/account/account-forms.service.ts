import { Injectable, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';

import { arabicNameValidator } from '../../shared/validators/arabic-name.validator';

/** The account forms. They live as long as the page, so typed text survives a section redraw. */
@Injectable()
export class AccountFormsService {
  private readonly formBuilder = inject(FormBuilder);

  readonly profile = this.formBuilder.nonNullable.group({
    displayName: [
      '',
      [
        Validators.required,
        // Two characters once trimmed, which is how the name is sent.
        Validators.pattern(/^\s*\S.*\S\s*$/),
        Validators.maxLength(100),
        arabicNameValidator(),
      ],
    ],
    phoneNumber: [''],
  });

  readonly password = this.formBuilder.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', Validators.required],
  });

  readonly email = this.formBuilder.nonNullable.group({
    newEmail: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
    token: ['', [Validators.required, Validators.pattern(/^[0-9٠-٩]{6}$/)]],
  });

  readonly deleteAccount = this.formBuilder.nonNullable.group({
    password: ['', Validators.required],
    confirmation: ['', Validators.required],
  });
}
