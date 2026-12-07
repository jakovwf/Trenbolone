import { CommonModule } from '@angular/common';
import { Component, OnDestroy, inject, signal } from '@angular/core';
import { Html5Qrcode, Html5QrcodeCameraScanConfig } from 'html5-qrcode';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { GymAccessApi, ScanResult } from '../data-access/gym-access.api';

type CameraDevice = {
  id: string;
  label: string;
};

@Component({
  selector: 'app-scan',
  imports: [CommonModule, AppAlert],
  templateUrl: './scan.html',
  styleUrl: './scan.css',
})
export class Scan implements OnDestroy {
  private readonly gymAccessApi = inject(GymAccessApi);

  private scanner: Html5Qrcode | null = null;
  private isProcessing = false;

  scanResult = signal<ScanResult | null>(null);
  scanStatus = signal<'success' | 'denied' | 'exit' | null>(null);
  scannerVisible = signal(false);
  errorMessage = signal<string | null>(null);

  openScanner(): void {
    if (this.scannerVisible()) {
      void this.closeScanner();
      return;
    }

    this.errorMessage.set(null);
    this.scanResult.set(null);
    this.scanStatus.set(null);
    this.scannerVisible.set(true);
    this.isProcessing = false;

    setTimeout(() => {
      void this.initScanner();
    }, 300);
  }

  async closeScanner(): Promise<void> {
    await this.stopScanner();
    this.scannerVisible.set(false);
    this.isProcessing = false;
  }

  private async initScanner(): Promise<void> {
    try {
      const readerElement = document.getElementById('reader');

      if (!readerElement) {
        this.errorMessage.set('Scanner element nije pronađen.');
        this.scannerVisible.set(false);
        return;
      }

      await this.stopScanner();

      const scanner = new Html5Qrcode('reader');
      this.scanner = scanner;

      const config: Html5QrcodeCameraScanConfig = {
        fps: 10,
        qrbox: {
          width: 260,
          height: 260,
        },
        aspectRatio: 1.0,
        disableFlip: false,
      };

      const cameras = await Html5Qrcode.getCameras();

      if (!cameras || cameras.length === 0) {
        this.errorMessage.set('Nije pronađena nijedna kamera.');
        this.scannerVisible.set(false);
        return;
      }

      console.log('Dostupne kamere:', cameras);

      const selectedCamera = this.pickBackCamera(cameras);

      try {
        await scanner.start(
          selectedCamera.id,
          config,
          decodedText => this.handleDecodedText(decodedText),
          error => console.debug('QR pokušaj:', error)
        );
      } catch (cameraIdError) {
        console.warn('Start preko camera.id nije uspeo, probam fallback:', cameraIdError);

        await scanner.start(
          { facingMode: 'environment' },
          config,
          decodedText => this.handleDecodedText(decodedText),
          error => console.debug('QR pokušaj:', error)
        );
      }
    } catch (error) {
      console.error('Scanner start error:', error);
      this.errorMessage.set('Kamera nije mogla da se pokrene. Proveri dozvolu za kameru i probaj ponovo.');
      this.scannerVisible.set(false);
      await this.stopScanner();
    }
  }

  private pickBackCamera(cameras: CameraDevice[]): CameraDevice {
    const backCamera = cameras.find(camera => {
      const label = camera.label.toLowerCase();

      return (
        label.includes('back') ||
        label.includes('rear') ||
        label.includes('environment') ||
        label.includes('zadnja') ||
        label.includes('ultra wide') ||
        label.includes('wide')
      );
    });

    return backCamera ?? cameras[cameras.length - 1];
  }

  private handleDecodedText(decodedText: string): void {
    if (this.isProcessing) {
      return;
    }

    this.isProcessing = true;

    console.log('QR scanned:', decodedText);

    this.stopScanner().then(() => {
      this.gymAccessApi.registerScan(decodedText).subscribe({
        next: response => {
          this.scannerVisible.set(false);
          this.scanResult.set(response);

          if (!response.accessGranted) {
            this.scanStatus.set('denied');
          } else if (response.exitedAt) {
            this.scanStatus.set('exit');
          } else {
            this.scanStatus.set('success');
          }

          setTimeout(() => {
            this.scanResult.set(null);
            this.scanStatus.set(null);
          }, 3000);
        },
        error: error => {
          console.error('Gym access scan error:', error);
          this.errorMessage.set('QR je skeniran, ali server je odbio zahtev.');
          this.scannerVisible.set(false);
          this.isProcessing = false;
        },
      });
    });
  }

  private async stopScanner(): Promise<void> {
    if (!this.scanner) {
      return;
    }

    try {
      if (this.scanner.isScanning) {
        await this.scanner.stop();
      }

      await this.scanner.clear();
    } catch (error) {
      console.warn('Scanner stop/clear warning:', error);
    } finally {
      this.scanner = null;
    }
  }

  ngOnDestroy(): void {
    void this.stopScanner();
  }
}
