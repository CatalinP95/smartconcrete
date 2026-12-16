import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PermissionDirective } from '@abp/ng.core';
import { ConfirmationService, Confirmation, ToasterService } from '@abp/ng.theme.shared';
import { OrderConstraintsService } from '../proxy/order-constraints';
import { AnalyzeMessageOutput, OrderConstraintDto } from '../proxy/order-constraints/dtos';

// Ecranul în care dispecerul lipește mesajul unui client, iar agenții LLM propun modificări ale comenzilor.
@Component({
  selector: 'app-order-constraint',
  templateUrl: './order-constraint.component.html',
  imports: [CommonModule, FormsModule, PermissionDirective],
})
export class OrderConstraintComponent implements OnInit {
  private constraintService = inject(OrderConstraintsService);
  private confirmation = inject(ConfirmationService);
  private toaster = inject(ToasterService);

  readonly typeLabels: Record<string, string> = {
    amanare: 'Amânare',
    modificare_volum: 'Modificare volum',
    anulare: 'Anulare',
    restrictie: 'Restricție',
    confirmare: 'Confirmare',
  };
  readonly typeColors: Record<string, string> = {
    amanare: 'bg-warning text-dark',
    modificare_volum: 'bg-info text-dark',
    anulare: 'bg-danger',
    restrictie: 'bg-secondary',
    confirmare: 'bg-success',
  };
  readonly states = [
    { value: '', label: 'Toate' },
    { value: 'Propusa', label: 'Propuse' },
    { value: 'Activa', label: 'Active' },
    { value: 'Aplicata', label: 'Aplicate' },
    { value: 'Respinsa', label: 'Respinse' },
    { value: 'Rezolvata', label: 'Rezolvate' },
  ];
  readonly modes = [
    { value: 'multi_agent', label: 'Multi-agent (3 agenți)' },
    { value: 'single_agent', label: 'Un singur apel LLM' },
    { value: 'regex', label: 'Reguli (fără LLM)' },
  ];

  message = '';
  mode = 'multi_agent';
  stateFilter = 'Propusa';
  analyzing = false;
  lastResult: AnalyzeMessageOutput | null = null;
  constraints: OrderConstraintDto[] = [];

  ngOnInit() {
    this.load();
  }

  load() {
    this.constraintService.getAll({ stateFilter: this.stateFilter || undefined }).subscribe(result => {
      this.constraints = result;
    });
  }

  analyze() {
    if (!this.message.trim() || this.analyzing) {
      return;
    }
    this.analyzing = true;
    this.lastResult = null;
    this.constraintService.analyze({ message: this.message, mode: this.mode }).subscribe({
      next: result => {
        this.analyzing = false;
        this.lastResult = result;
        if (!result.success) {
          this.toaster.error(result.error ?? 'Analiza a eșuat.');
          return;
        }
        if (result.proposals.length === 0) {
          this.toaster.info('Mesajul nu afectează nicio comandă.');
        }
        this.stateFilter = 'Propusa';
        this.load();
      },
      error: () => {
        this.analyzing = false;
        this.toaster.error('Analiza nu a primit răspuns. Verificați serviciul de agenți sau folosiți varianta „Reguli (fără LLM)”.');
      },
    });
  }

  apply(row: OrderConstraintDto) {
    this.confirmation
      .warn(`Aplicați „${this.typeLabels[row.type] ?? row.type}” pe comanda ${row.orderCode}?`, 'Confirmare')
      .subscribe(status => {
        if (status === Confirmation.Status.confirm) {
          this.constraintService.apply(row.id).subscribe(() => {
            this.toaster.success('Comanda a fost actualizată.');
            this.load();
          });
        }
      });
  }

  reject(row: OrderConstraintDto) {
    this.constraintService.reject(row.id).subscribe(() => this.load());
  }

  resolve(row: OrderConstraintDto) {
    this.constraintService.resolve(row.id).subscribe(() => {
      this.toaster.success('Restricția a fost închisă.');
      this.load();
    });
  }

  copyReply() {
    if (this.lastResult?.replyDraft) {
      navigator.clipboard.writeText(this.lastResult.replyDraft);
      this.toaster.info('Răspunsul a fost copiat.');
    }
  }

  // Aplicarea cere comanda identificată și valorile necesare tipului.
  canApply(row: OrderConstraintDto): boolean {
    if (!row.orderId) {
      return false;
    }
    if (row.type === 'amanare') {
      return !!row.proposedDate || !!row.proposedTime;
    }
    if (row.type === 'modificare_volum') {
      return (row.proposedVolume ?? 0) > 0;
    }
    return true;
  }

  isLate(row: OrderConstraintDto): boolean {
    return !!row.lastResponsibleMoment && new Date(row.lastResponsibleMoment) < new Date();
  }
}
