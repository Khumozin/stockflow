export interface DialogData<T = undefined> {
  title: string;
  description: string;
  /** Registered ng-icon name shown next to the title. */
  icon?: string;
  data?: T;
}
