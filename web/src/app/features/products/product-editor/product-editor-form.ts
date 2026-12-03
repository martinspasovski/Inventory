import { FormArray, FormControl, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import type { Translation } from '../data-access/product-contracts';

export const ENGLISH = 'en';
export const LANGUAGES = [
  { code: ENGLISH, label: 'English' },
  { code: 'mk', label: 'Macedonian' },
  { code: 'fr', label: 'French' },
];
export const EDIT_LIMITS = {
  sku: 64,
  name: 200,
  description: 2_000,
  stock: 2_147_483_647,
};
export const PRICE_STEP = 0.01;

const SKU_PATTERN = /^[a-z0-9_-]+$/i;
const PRICE_PATTERN = /^\d{1,16}(?:\.\d{1,2})?$/;

function trimmedMaxLength(max: number): ValidatorFn {
  return (control) => {
    const length = String(control.value).trim().length;
    return length > max ? { maxlength: { requiredLength: max, actualLength: length } } : null;
  };
}

const requiredText: ValidatorFn = (control) =>
  String(control.value).trim() ? null : { required: true };

const skuFormat: ValidatorFn = (control) =>
  !control.value || SKU_PATTERN.test(String(control.value).trim()) ? null : { skuFormat: true };

const priceFormat: ValidatorFn = (control) =>
  control.value === null || PRICE_PATTERN.test(String(control.value))
    ? null
    : { priceFormat: true };

const wholeNumber: ValidatorFn = (control) =>
  control.value === null || Number.isInteger(control.value) ? null : { wholeNumber: true };

export function translationRow(translation: Translation) {
  return new FormGroup({
    languageCode: new FormControl(translation.languageCode, { nonNullable: true }),
    name: new FormControl(translation.name, {
      nonNullable: true,
      validators: [requiredText, trimmedMaxLength(EDIT_LIMITS.name)],
    }),
    description: new FormControl(translation.description ?? '', {
      nonNullable: true,
      validators: [Validators.maxLength(EDIT_LIMITS.description)],
    }),
  });
}

export function makeProductForm() {
  return new FormGroup({
    sku: new FormControl('', {
      nonNullable: true,
      validators: [requiredText, trimmedMaxLength(EDIT_LIMITS.sku), skuFormat],
    }),
    price: new FormControl<number | null>(null, [Validators.required, priceFormat]),
    quantityInStock: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(EDIT_LIMITS.stock),
      wholeNumber,
    ]),
    categoryIds: new FormControl<number[]>([], { nonNullable: true }),
    translations: new FormArray<ReturnType<typeof translationRow>>([]),
  });
}
