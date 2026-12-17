import { QueryKey } from '@tanstack/angular-query-experimental';
import { BaseDialog } from './base-dialog';

/**
 * Base for "edit" dialogs. The entity being edited arrives as `context.data`.
 * Implement `formKey`, `entityName`, `editFn()` and `invalidateKeys()`.
 */
export abstract class BaseEditDialog<TEntity, TUpdate> extends BaseDialog<
  TEntity,
  TUpdate
> {
  protected override verb = 'updated' as const;

  protected abstract editFn(entity: TEntity, value: TUpdate): Promise<unknown>;
  protected abstract override invalidateKeys(): QueryKey[];

  protected get entity(): TEntity {
    const entity = this._context.data;
    if (entity === undefined) {
      throw new Error('Edit dialog opened without an entity.');
    }
    return entity;
  }

  protected override save(value: TUpdate): Promise<unknown> {
    return this.editFn(this.entity, value);
  }
}
