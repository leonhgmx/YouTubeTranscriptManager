import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranscriptStatus } from './transcript-status';

describe('TranscriptStatus', () => {
  let fixture: ComponentFixture<TranscriptStatus>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [TranscriptStatus] }).compileComponents();
    fixture = TestBed.createComponent(TranscriptStatus);
  });

  it('renders nothing for idle or success status', () => {
    fixture.componentRef.setInput('status', 'idle');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent.trim()).toBe('');

    fixture.componentRef.setInput('status', 'success');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent.trim()).toBe('');
  });

  it('shows the loading indicator while loading', () => {
    fixture.componentRef.setInput('status', 'loading');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Procesando transcripción');
  });

  it('shows the mapped title and message for a known failure reason', () => {
    fixture.componentRef.setInput('status', 'error');
    fixture.componentRef.setInput('error', { reason: 'VideoUnavailable', message: 'El video no existe.' });
    fixture.detectChanges();

    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('Video no disponible');
    expect(text).toContain('El video no existe.');
  });

  it('falls back to a generic title when there is no failure reason', () => {
    fixture.componentRef.setInput('status', 'error');
    fixture.componentRef.setInput('error', { reason: null, message: 'Algo salió mal.' });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Error');
  });

  it('renders nothing for error status without an error object', () => {
    fixture.componentRef.setInput('status', 'error');
    fixture.componentRef.setInput('error', null);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent.trim()).toBe('');
  });
});
