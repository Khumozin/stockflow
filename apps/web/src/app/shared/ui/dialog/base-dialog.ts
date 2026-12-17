import { inject, signal } from '@angular/core';
import { FormGroup, NonNullableFormBuilder } from '@angular/forms';
import { BrnDialogRef, injectBrnDialogContext } from '@spartan-ng/brain/dialog';
import {
  injectMutation,
  injectQueryClient,
  QueryKey,
} from '@tanstack/angular-query-experimental';
import { toast } from 'ngx-sonner';
import { DialogData } from './dialog-data.model';

/**
 * Shared dialog plumbing: the parent form, the dialog context, and a mutation that invalidates
 * queries, toasts, and closes the dialog. Subclasses decide what the mutation does.
 */
export abstract class BaseDialog<TData, TValue> {
  protected readonly _fb = inject(NonNullableFormBuilder);
  protected readonly _dialogRef = inject<BrnDialogRef<boolean>>(BrnDialogRef);
  protected readonly _context = injectBrnDialogContext<DialogData<TData>>();
  readonly #queryClient = injectQueryClient();

  protected readonly _form: FormGroup = this._fb.group({});
  protected readonly _submitted = signal(false);

  /** Key of the sub-form group inside the parent form. */
  protected abstract readonly formKey: string;
  /** Human name used in toasts, for example `product`. */
  protected abstract readonly entityName: string;
  protected abstract verb: 'created' | 'updated';
  protected abstract invalidateKeys(): QueryKey[];
  protected abstract save(value: TValue): Promise<unknown>;

  protected readonly _mutation = injectMutation(() => ({
    mutationFn: (value: TValue) => this.save(value),
    onSuccess: async () => {
      await Promise.all(
        this.invalidateKeys().map(queryKey =>
          this.#queryClient.invalidateQueries({ queryKey }),
        ),
      );
      toast.success(`The ${this.entityName} was ${this.verb} successfully.`);
      this._dialogRef.close(true);
    },
    onError: (error: Error) => toast.error(error.message),
  }));

  protected readonly isLoading = this._mutation.isPending;

  protected submit(): void {
    this._submitted.set(true);
    this._form.markAllAsTouched();
    if (this._form.invalid) {
      return;
    }
    this._mutation.mutate(this._form.getRawValue()[this.formKey] as TValue);
  }

  protected cancel(): void {
    this._dialogRef.close(false);
  }
}
