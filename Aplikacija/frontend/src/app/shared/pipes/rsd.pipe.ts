import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'rsd',
  standalone: true,
})
export class RsdPipe implements PipeTransform {
  private readonly formatter = new Intl.NumberFormat('sr-RS', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  transform(value: number | null | undefined): string {
    const amount = Number(value ?? 0);
    const safeAmount = Number.isFinite(amount) ? amount : 0;

    return `${this.formatter.format(safeAmount)} RSD`;
  }
}
