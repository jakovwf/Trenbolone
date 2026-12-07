import { Component, input } from '@angular/core';

@Component({
  selector: 'app-ui-button',
  imports: [],
  templateUrl: './ui-button.html',
  styleUrl: './ui-button.css',
})
export class UiButton {
  variant = input<'primary' | 'outline'>('primary');
  type = input<'button' | 'submit'>('button');
  fullWidth = input<boolean>(false);
  enabled = input<boolean>(true);
  disabled = input<boolean>(false);
  liftOnHover = input<boolean>(true);
}
