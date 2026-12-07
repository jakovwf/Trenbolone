import { AfterViewInit, Directive, ElementRef, OnDestroy, inject, output } from '@angular/core';

@Directive({
  selector: '[appInfiniteScrollTrigger]',
})
export class InfiniteScrollTriggerDirective implements AfterViewInit, OnDestroy {
  private readonly element = inject(ElementRef<HTMLElement>);
  private observer: IntersectionObserver | null = null;

  reached = output<void>();

  ngAfterViewInit(): void {
    this.observer = new IntersectionObserver(
      entries => {
        if (entries.some(entry => entry.isIntersecting)) {
          this.reached.emit();
        }
      },
      { rootMargin: '240px 0px', threshold: 0.01 },
    );
    this.observer.observe(this.element.nativeElement);
  }

  ngOnDestroy(): void {
    this.observer?.disconnect();
  }
}
