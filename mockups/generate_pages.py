"""
Generează fișiere HTML individuale pentru fiecare pagină mockup.
Rulează: python generate_pages.py
"""
import os

OUT = os.path.dirname(os.path.abspath(__file__))

SHARED_CSS = """
    body { margin: 0; font-family: Arial, sans-serif; background: #f0f0f0; font-size: 14px; }
    .sidebar {
      width: 200px; min-height: 100vh; background: #343a40; color: #adb5bd;
      position: fixed; left: 0; top: 0; bottom: 0; z-index: 100;
    }
    .sidebar-logo { padding: 15px; border-bottom: 1px solid #495057;
      font-size: 16px; font-weight: bold; color: #fff; }
    .sidebar-section { font-size: 11px; color: #6c757d; padding: 12px 15px 3px; }
    .sidebar-item { display: block; padding: 8px 15px; color: #adb5bd; text-decoration: none; font-size: 13px; }
    .sidebar-item:hover { background: #495057; color: #fff; }
    .sidebar-item.active { background: #0d6efd; color: #fff; }
    .sidebar-item i { margin-right: 8px; }
    .topbar { position: fixed; left: 200px; right: 0; top: 0; height: 48px; background: #fff;
      border-bottom: 1px solid #dee2e6; z-index: 99; display: flex; align-items: center; padding: 0 16px; }
    .topbar-right { margin-left: auto; display: flex; align-items: center; gap: 10px; }
    .topbar-avatar { width: 32px; height: 32px; border-radius: 50%; background: #0d6efd;
      display: flex; align-items: center; justify-content: center; color: #fff; font-size: 12px; font-weight: bold; }
    .main-content { margin-left: 200px; padding-top: 64px; min-height: 100vh; padding: 64px 16px 20px 216px; }
    .btn-xs { padding: 2px 6px; font-size: 12px; }
    .row-highlight-blue { background: #cfe2ff !important; }
    .row-highlight-yellow { background: #fff3cd !important; }
    .filter-bar { background: #fff; border: 1px solid #dee2e6; padding: 10px 14px; margin-bottom: 12px; }
    .form-section-title { font-weight: bold; border-bottom: 1px solid #dee2e6; padding-bottom: 4px; margin: 10px 0 8px; }
    .mention-dot::before { content: "-"; margin-right: 5px; }
    .mock-modal { background: #fff; border: 1px solid #dee2e6; }
    .mock-modal .modal-header { border-bottom: 1px solid #dee2e6; padding: 12px 16px; }
    .mock-modal .modal-body { padding: 16px; }
    .mock-modal .modal-footer { border-top: 1px solid #dee2e6; padding: 10px 16px; background: #f8f9fa; }
"""

def sidebar(active):
    items = [
        ("home",     "fa-chart-pie",      "Dashboard"),
        ("orders",   "fa-clipboard-list", "Comenzi"),
        ("products", "fa-cube",           "Produse"),
        ("partners", "fa-handshake",      "Parteneri"),
        ("stations", "fa-industry",       "Stații"),
        ("cars",     "fa-truck",          "Automobile"),
        ("drivers",  "fa-id-card",        "Șoferi"),
    ]
    html = '<div class="sidebar">'
    html += '<div class="sidebar-logo">Smart<span>Concrete</span></div>'
    html += '<div class="sidebar-section">Principal</div>'
    for key, icon, label in items[:2]:
        cls = ' active' if key == active else ''
        html += f'<a class="sidebar-item{cls}" href="{key}.html"><i class="fas {icon}"></i>{label}</a>'
    html += '<div class="sidebar-section">Configurare</div>'
    for key, icon, label in items[2:]:
        cls = ' active' if key == active else ''
        html += f'<a class="sidebar-item{cls}" href="{key}.html"><i class="fas {icon}"></i>{label}</a>'
    html += '<div class="sidebar-section">Nomenclatoare</div>'
    for key, icon, label in [
        ("nomenclature","fa-list","Elemente"), ("nomenclature","fa-tags","Tipuri articole"),
        ("nomenclature","fa-ruler","Unități măsură"), ("nomenclature","fa-comment-alt","Mențiuni"),
        ("nomenclature","fa-traffic-light","Stări"),
    ]:
        cls = ' active' if key == active else ''
        html += f'<a class="sidebar-item{cls}" href="{key}.html"><i class="fas {icon}"></i>{label}</a>'
    html += '<div style="margin-top:auto;padding:14px 18px;font-size:12px;color:#6c7a9c;border-top:1px solid rgba(255,255,255,.07)"><i class="fas fa-user-circle me-1"></i>Admin User</div>'
    html += '</div>'
    return html

def topbar(title):
    return f'''<div class="topbar">
      <div style="font-size:14px;color:#6c757d">{title}</div>
      <div class="topbar-right">
        <button class="btn btn-sm btn-outline-secondary"><i class="fas fa-bell"></i></button>
        <button class="btn btn-sm btn-outline-secondary"><i class="fas fa-cog"></i></button>
        <div class="topbar-avatar">A</div>
      </div>
    </div>'''

def wrap(active_menu, title, body):
    return f'''<!DOCTYPE html>
<html lang="ro">
<head>
  <meta charset="UTF-8"/>
  <meta name="viewport" content="width=device-width,initial-scale=1"/>
  <title>SmartConcrete – {title}</title>
  <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css"/>
  <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.0/css/all.min.css"/>
  <style>{SHARED_CSS}</style>
</head>
<body>
{sidebar(active_menu)}
{topbar(title)}
<div class="main-content">{body}</div>
<script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
</body>
</html>'''

# ─────────────────────────────────────────────
# PAGINI
# ─────────────────────────────────────────────

PAGES = {}

# ── 1. ORDERS ──────────────────────────────
PAGES["orders"] = ("orders", "Comenzi", """
<div class="filter-bar mb-2">
  <div class="d-flex align-items-center gap-2">
    <label class="me-1">Dată</label>
    <button class="btn btn-secondary btn-sm"><i class="fa fa-calendar"></i></button>
    <button class="btn btn-secondary btn-sm"><i class="fa fa-angle-double-left"></i></button>
    <div class="input-group" style="max-width:160px">
      <input class="form-control form-control-sm" value="2026-05-09"/>
      <button class="btn btn-outline-secondary btn-sm"><i class="fa fa-calendar-alt"></i></button>
    </div>
    <button class="btn btn-secondary btn-sm"><i class="fa fa-angle-double-right"></i></button>
  </div>
  <div class="d-flex align-items-center flex-wrap gap-3 ms-3">
    <label>Status</label>
    <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input" checked><label class="form-check-label">Inregistrat</label></div>
    <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input" checked><label class="form-check-label">Confirmat</label></div>
    <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input" checked><label class="form-check-label">In livrare</label></div>
    <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input"><label class="form-check-label">Finalizat</label></div>
    <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input"><label class="form-check-label">Anulat</label></div>
  </div>
</div>

<div class="card mb-3">
  <div class="card-header d-flex justify-content-between align-items-center">
    <b>Comenzi</b>
    <button class="btn btn-sm btn-primary"><i class="fa fa-plus me-1"></i>Adaugă</button>
  </div>
  <div class="card-body p-0" style="overflow-x:auto">
    <table class="table table-sm table-bordered mb-0">
      <thead class="table-light"><tr>
        <th style="width:60px">Actiuni</th><th>Status</th><th>Ora</th><th>Data</th>
        <th>Client</th><th>Produs</th><th>Adresa</th>
        <th>Solicitat</th><th>Livrat</th><th>Statie Nord</th><th>Statie Sud</th>
        <th>Observatii</th><th>Pompa</th><th>Element</th><th>Telefon</th><th>Contact</th><th>Cod</th>
      </tr></thead>
      <tbody>
        <tr>
          <td><button class="btn btn-warning btn-xs"><i class="fas fa-pencil-alt"></i></button></td>
          <td>Confirmat</td>
          <td>07:00</td><td>09.05.2026</td><td>SC Construct SRL</td><td>C25/30 XC2</td>
          <td>Str. Mihai Viteazu 14</td><td>60</td><td>40</td><td>40</td><td>-</td>
          <td>Urgent!</td><td>Da</td><td>Fundatie</td>
          <td>0722 111 222</td><td>Ion Popescu</td><td>CMD-2026-0042</td>
        </tr>
        <tr class="table-info">
          <td><button class="btn btn-warning btn-xs"><i class="fas fa-pencil-alt"></i></button></td>
          <td>In livrare</td>
          <td>08:30</td><td>09.05.2026</td><td>Alfa Construct SA</td><td>C30/37 XC3</td>
          <td>Bd. Unirii 5</td><td>80</td><td>80</td><td>-</td><td>80</td>
          <td></td><td>Nu</td><td>Stalp</td><td>0744 333 444</td><td>Maria Ionescu</td><td>CMD-2026-0041</td>
        </tr>
        <tr class="table-warning">
          <td><button class="btn btn-warning btn-xs"><i class="fas fa-pencil-alt"></i></button></td>
          <td>Inregistrat</td>
          <td>10:00</td><td>09.05.2026</td><td>Beta Infra SRL</td><td>C20/25 XC1</td>
          <td>Calea Floreasca 22</td><td>30</td><td>0</td><td>30</td><td>-</td>
          <td></td><td>Nu</td><td>Placa</td><td>0733 555 666</td><td>Andrei Stan</td><td>CMD-2026-0043</td>
        </tr>
        <tr>
          <td><button class="btn btn-warning btn-xs"><i class="fas fa-pencil-alt"></i></button></td>
          <td>Confirmat</td>
          <td>13:00</td><td>09.05.2026</td><td>Gamma Build SRL</td><td>C25/30 XC2</td>
          <td>Str. Victoriei 8</td><td>50</td><td>0</td><td>25</td><td>25</td>
          <td></td><td>Nu</td><td>Grinda</td><td>0755 777 888</td><td>Elena Popa</td><td>CMD-2026-0044</td>
        </tr>
        <tr class="table-info">
          <td><button class="btn btn-warning btn-xs"><i class="fas fa-pencil-alt"></i></button></td>
          <td>In livrare</td>
          <td>15:30</td><td>09.05.2026</td><td>Delta Invest SA</td><td>C35/45 XC4</td>
          <td>Str. Principala 1</td><td>120</td><td>72</td><td>72</td><td>-</td>
          <td>Macarale in zona</td><td>Da</td><td>Panou</td>
          <td>0766 999 000</td><td>Radu Marin</td><td>CMD-2026-0040</td>
        </tr>
      </tbody>
    </table>
    <div class="d-flex justify-content-between align-items-center px-2 py-1 border-top" style="font-size:12px">
      <span class="text-muted">5 / pagina - Total: 17</span>
      <nav><ul class="pagination pagination-sm mb-0">
        <li class="page-item disabled"><a class="page-link">«</a></li>
        <li class="page-item active"><a class="page-link">1</a></li>
        <li class="page-item"><a class="page-link">2</a></li>
        <li class="page-item"><a class="page-link">3</a></li>
        <li class="page-item"><a class="page-link">»</a></li>
      </ul></nav>
    </div>
  </div>
</div>

<div class="row g-2">
  <div class="col-lg-8">
    <div class="card">
      <div class="card-header">
        <div class="d-flex align-items-center gap-3">
          <label>Statii</label>
          <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input" checked><label class="form-check-label">Statie Nord</label></div>
          <div class="form-check form-check-inline mb-0"><input type="checkbox" class="form-check-input" checked><label class="form-check-label">Statie Sud</label></div>
        </div>
      </div>
      <div class="card-body p-0" style="overflow-x:auto">
        <table class="table table-sm table-bordered mb-0">
          <thead class="table-light"><tr><th>Status</th><th>Data</th><th>Client</th><th>Aviz</th><th>Cant. Aviz</th><th>Cant.</th><th>Retur</th><th>Statie</th><th>Adresa</th><th>Nr. auto</th><th>Delegat</th></tr></thead>
          <tbody>
            <tr><td>In livrare</td><td>09.05.2026</td><td>SC Construct SRL</td><td>AV-001245</td><td>8</td><td>8</td><td>0</td><td>Statie Nord</td><td>Str. Mihai Viteazu 14</td><td>B 22 XYZ</td><td>Gheorghe Dinu</td></tr>
            <tr><td>In livrare</td><td>09.05.2026</td><td>SC Construct SRL</td><td>AV-001246</td><td>8</td><td>8</td><td>0</td><td>Statie Nord</td><td>Str. Mihai Viteazu 14</td><td>B 33 ABC</td><td>Vasile Mihai</td></tr>
            <tr><td>Finalizat</td><td>09.05.2026</td><td>Alfa Construct SA</td><td>AV-001244</td><td>10</td><td>10</td><td>0</td><td>Statie Sud</td><td>Bd. Unirii 5</td><td>IF 44 DEF</td><td>Ion Rotaru</td></tr>
            <tr><td>Inregistrat</td><td>09.05.2026</td><td>Gamma Build SRL</td><td>-</td><td>-</td><td>0</td><td>0</td><td>Statie Nord</td><td>Str. Victoriei 8</td><td>-</td><td>-</td></tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
  <div class="col-lg-4">
    <div class="card">
      <div class="card-body">
        <div class="mb-2">
          <label class="form-label">Statie</label>
          <select class="form-select form-select-sm"><option selected>Statie Nord</option><option>Statie Sud</option></select>
        </div>
        <div class="form-section-title">Mentiuni de azi</div>
        <div class="mention-dot mb-1">Revizie programata agregat - 14:00</div>
        <div class="mention-dot mb-1">Verificare pompa - Statie Nord</div>
        <div class="mention-dot mb-1">Personal redus vineri</div>
      </div>
    </div>
  </div>
</div>
""")

# ── 2. ORDER MODAL ─────────────────────────
PAGES["order-modal"] = ("orders", "Modal Comanda — CMD-2026-0042", """
<div class="mock-modal">
  <div class="modal-header d-flex align-items-center">
    <h5 class="modal-title me-3">Editare Comandă — CMD-2026-0042</h5>
    <div class="d-flex align-items-center ms-3">
      <label class="me-2 fw-bold mb-0">Status</label>
      <select class="form-select form-select-sm" style="max-width:200px"><option>Confirmat</option><option>In livrare</option><option>Finalizat</option></select>
    </div>
    <button class="btn-close ms-auto"></button>
  </div>
  <div class="modal-body">
    <div class="row g-2 mb-3">
      <div class="col-md-4"><label class="form-label">Cod Comandă</label><input class="form-control form-control-sm" value="CMD-2026-0042" readonly/></div>
      <div class="col-md-4"><label class="form-label">Status</label><select class="form-select form-select-sm"><option>Confirmat</option></select></div>
    </div>
    <div class="row g-2 mb-3">
      <div class="col-md-6"><label class="form-label">Client</label><select class="form-select form-select-sm"><option>SC Construct SRL | Ion Popescu</option></select></div>
      <div class="col-md-6"><label class="form-label">Adresă</label><select class="form-select form-select-sm"><option>Str. Mihai Viteazu 14, Sector 3, București</option></select></div>
    </div>
    <div class="row g-2 mb-3">
      <div class="col-md-4"><label class="form-label">Persoană Contact</label>
        <div class="input-group input-group-sm"><input class="form-control" value="Ion Popescu"/><button class="btn btn-outline-secondary"><i class="fas fa-id-card"></i></button></div>
      </div>
      <div class="col-md-4"><label class="form-label">Telefon</label><input class="form-control form-control-sm" value="0722 111 222"/></div>
      <div class="col-md-4"><label class="form-label">Data</label><input type="date" class="form-control form-control-sm" value="2026-05-09"/></div>
    </div>
    <div class="row g-2 mb-3">
      <div class="col-md-3"><label class="form-label">Oră</label><input type="time" class="form-control form-control-sm" value="07:00"/></div>
      <div class="col-md-3"><label class="form-label">Produs</label><select class="form-select form-select-sm"><option>C25/30 XC2</option></select></div>
      <div class="col-md-3"><label class="form-label">Pompă</label><input class="form-control form-control-sm" value="Da"/></div>
      <div class="col-md-3"><label class="form-label">Restricții</label><input class="form-control form-control-sm" value="" placeholder="—"/></div>
    </div>
    <div class="row g-2 mb-3">
      <div class="col-md-3"><label class="form-label">Element Turnare</label><select class="form-select form-select-sm"><option>Fundație</option></select></div>
      <div class="col-md-3"><label class="form-label">Volum Solicitat (m³)</label><input type="number" class="form-control form-control-sm" value="60"/></div>
      <div class="col-md-3"><label class="form-label">Stație Nord (m³)</label><input type="number" class="form-control form-control-sm" value="40"/></div>
      <div class="col-md-3"><label class="form-label">Stație Sud (m³)</label><input type="number" class="form-control form-control-sm" value="20"/></div>
    </div>
    <div class="row g-2 mb-3">
      <div class="col-md-4"><label class="form-label text-danger fw-bold">Observații</label><textarea class="form-control form-control-sm" rows="2">Urgent! Turnare programată dimineața.</textarea></div>
      <div class="col-md-3"><label class="form-label">Volum Livrat (m³)</label><input type="number" class="form-control form-control-sm" value="40" readonly/></div>
      <div class="col-md-3"><label class="form-label">Rămas de Livrat (m³)</label><input type="number" class="form-control form-control-sm" value="20" readonly/></div>
    </div>

    <div class="d-flex justify-content-between align-items-center mb-2">
      <div class="form-section-title mb-0">Livrări (Avize)</div>
      <button class="btn btn-sm btn-primary"><i class="fas fa-plus me-1"></i>Livrare nouă</button>
    </div>
    <table class="table table-sm table-bordered mb-0">
      <thead><tr><th style="width:120px">Acțiuni</th><th>Status</th><th>Stație</th><th>Cant. Livrat</th><th>Retur</th><th>Aviz</th><th>Cant. Aviz</th><th>Nr. auto</th><th>Delegat</th></tr></thead>
      <tbody>
        <tr><td><button class="btn btn-warning btn-xs me-1"><i class="fas fa-pencil-alt"></i></button><button class="btn btn-danger btn-xs"><i class="fas fa-trash"></i></button></td><td>In livrare</td><td>Stație Nord</td><td>8</td><td>0</td><td>AV-001245</td><td>8</td><td>B 22 XYZ</td><td>Gheorghe Dinu</td></tr>
        <tr><td><button class="btn btn-warning btn-xs me-1"><i class="fas fa-pencil-alt"></i></button><button class="btn btn-danger btn-xs"><i class="fas fa-trash"></i></button></td><td>In livrare</td><td>Stație Nord</td><td>8</td><td>0</td><td>AV-001246</td><td>8</td><td>B 33 ABC</td><td>Vasile Mihai</td></tr>
        <tr><td><button class="btn btn-warning btn-xs me-1"><i class="fas fa-pencil-alt"></i></button><button class="btn btn-danger btn-xs"><i class="fas fa-trash"></i></button></td><td>Finalizat</td><td>Stație Nord</td><td>8</td><td>0</td><td>AV-001243</td><td>8</td><td>IF 55 GHI</td><td>Marius Popa</td></tr>
        <tr><td><button class="btn btn-warning btn-xs me-1"><i class="fas fa-pencil-alt"></i></button><button class="btn btn-danger btn-xs"><i class="fas fa-trash"></i></button></td><td>Finalizat</td><td>Stație Nord</td><td>8</td><td>0</td><td>AV-001242</td><td>8</td><td>IF 66 JKL</td><td>Florin Vasile</td></tr>
      </tbody>
    </table>
  </div>
  <div class="modal-footer">
    <div class="me-auto d-flex align-items-center gap-2">
      <label class="fw-bold mb-0">Status</label>
      <select class="form-select form-select-sm" style="max-width:200px"><option>Confirmat</option></select>
    </div>
    <button class="btn btn-secondary btn-sm">Închide</button>
    <button class="btn btn-primary btn-sm"><i class="fa fa-save me-1"></i>Salvează</button>
    <button class="btn btn-success btn-sm"><i class="fa fa-save me-1"></i>Salvează și Închide</button>
  </div>
</div>
""")

# ── 3. DELIVERY MODAL ──────────────────────
PAGES["delivery-modal"] = ("orders", "Modal Livrare Noua", """
<style>.lbl { width:110px; flex-shrink:0; }</style>
<div class="mock-modal">
  <div class="modal-header d-flex align-items-center">
    <h5 class="modal-title me-3">Creare Livrare Nouă</h5>
    <div class="d-flex align-items-center ms-3">
      <label class="me-2 fw-bold mb-0">Status</label>
      <select class="form-select form-select-sm" style="max-width:200px"><option>Inregistrat</option><option>Expediat</option><option>Finalizat</option></select>
    </div>
    <button class="btn-close ms-auto"></button>
  </div>
  <div class="modal-body">
    <div class="row g-3 mb-2">
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Data</label><input class="form-control form-control-sm" value="09/05/2026" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Client</label><input class="form-control form-control-sm" value="SC Construct SRL" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Adresă</label><input class="form-control form-control-sm" value="Str. Mihai Viteazu 14" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Comandă</label><input class="form-control form-control-sm" value="CMD-2026-0042" readonly/></div></div>
    </div>
    <div class="row g-3 mb-2">
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Stație</label><select class="form-select form-select-sm"><option>Stație Nord</option><option>Stație Sud</option></select></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Produs</label><input class="form-control form-control-sm" value="C25/30 XC2" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Nr. auto</label><input class="form-control form-control-sm" value="B 22 XYZ"/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><button class="btn btn-outline-secondary btn-sm"><i class="fa fa-id-card"></i></button><label class="mb-0 fw-semibold me-1">Delegat</label><input class="form-control form-control-sm" value="Gheorghe Dinu"/></div></div>
    </div>
    <div class="row g-3 mb-2">
      <div class="col-md-3"><div class="d-flex align-items-center gap-1"><label class="lbl mb-0">Aviz</label><button class="btn btn-outline-secondary btn-sm"><i class="fa fa-refresh"></i></button><input class="form-control form-control-sm" value="AV-001247"/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Cant. Aviz</label><input type="number" class="form-control form-control-sm" value="8"/></div></div>
    </div>
    <div class="row g-3 mb-2">
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Cant. Comandă</label><input type="number" class="form-control form-control-sm" value="60" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Cant. Livrat</label><input type="number" class="form-control form-control-sm" value="40" readonly/></div></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Rămas</label><input type="number" class="form-control form-control-sm" value="20" readonly/></div></div>
    </div>
    <div class="row g-3 mb-2">
      <div class="col-md-3"></div>
      <div class="col-md-3"><div class="d-flex align-items-center gap-2"><label class="lbl mb-0">Retur (m³)</label><input type="number" class="form-control form-control-sm" value="0"/></div></div>
    </div>
  </div>
  <div class="modal-footer">
    <div class="me-auto d-flex align-items-center gap-2">
      <label class="fw-bold mb-0">Status</label>
      <select class="form-select form-select-sm" style="max-width:200px"><option>Inregistrat</option></select>
    </div>
    <button class="btn btn-secondary btn-sm">Închide</button>
    <button class="btn btn-primary btn-sm"><i class="fa fa-save me-1"></i>Salvează</button>
  </div>
</div>
""")

# ── 4. HOME ────────────────────────────────
PAGES["home"] = ("home", "Dashboard", """
<div class="row g-3 mb-3">
  <div class="col-md-3"><div class="card text-center p-3"><div style="font-size:26px;font-weight:bold">17</div><div class="text-muted">Comenzi azi</div></div></div>
  <div class="col-md-3"><div class="card text-center p-3"><div style="font-size:26px;font-weight:bold">340 m3</div><div class="text-muted">Volum livrat azi</div></div></div>
  <div class="col-md-3"><div class="card text-center p-3"><div style="font-size:26px;font-weight:bold">4</div><div class="text-muted">In livrare acum</div></div></div>
  <div class="col-md-3"><div class="card text-center p-3"><div style="font-size:26px;font-weight:bold">580 m3</div><div class="text-muted">Predictie saptamana urm.</div></div></div>
</div>
<div class="card">
  <div class="card-header"><b>Consum Saptamana Trecuta vs Predictie Saptamana Viitoare</b></div>
  <div class="card-body d-flex flex-column align-items-center" style="min-height:360px;justify-content:center">
    <svg width="480" height="260" viewBox="0 0 480 260" xmlns="http://www.w3.org/2000/svg">
      <!-- Left donut: Last week -->
      <circle cx="120" cy="120" r="85" fill="none" stroke="#ddd" stroke-width="40"/>
      <circle cx="120" cy="120" r="85" fill="none" stroke="#0d6efd" stroke-width="40" stroke-dasharray="320 214" stroke-dashoffset="0" transform="rotate(-90 120 120)"/>
      <circle cx="120" cy="120" r="85" fill="none" stroke="#6c757d" stroke-width="40" stroke-dasharray="150 384" stroke-dashoffset="-320" transform="rotate(-90 120 120)"/>
      <circle cx="120" cy="120" r="85" fill="none" stroke="#adb5bd" stroke-width="40" stroke-dasharray="64 470" stroke-dashoffset="-470" transform="rotate(-90 120 120)"/>
      <circle cx="120" cy="120" r="52" fill="white"/>
      <text x="120" y="116" text-anchor="middle" font-size="11" fill="#333" font-weight="bold">Sapt.</text>
      <text x="120" y="130" text-anchor="middle" font-size="11" fill="#333" font-weight="bold">trecuta</text>
      <text x="120" y="230" text-anchor="middle" font-size="10" fill="#666">Sapt. 18 / 2026</text>

      <!-- Right donut: Next week prediction -->
      <circle cx="360" cy="120" r="85" fill="none" stroke="#ddd" stroke-width="40"/>
      <circle cx="360" cy="120" r="85" fill="none" stroke="#0d6efd" stroke-width="40" stroke-dasharray="360 174" stroke-dashoffset="0" transform="rotate(-90 360 120)"/>
      <circle cx="360" cy="120" r="85" fill="none" stroke="#6c757d" stroke-width="40" stroke-dasharray="130 404" stroke-dashoffset="-360" transform="rotate(-90 360 120)"/>
      <circle cx="360" cy="120" r="85" fill="none" stroke="#adb5bd" stroke-width="40" stroke-dasharray="44 490" stroke-dashoffset="-490" transform="rotate(-90 360 120)"/>
      <circle cx="360" cy="120" r="52" fill="white"/>
      <text x="360" y="116" text-anchor="middle" font-size="11" fill="#333" font-weight="bold">Predictie</text>
      <text x="360" y="130" text-anchor="middle" font-size="11" fill="#333" font-weight="bold">sapt. vii.</text>
      <text x="360" y="230" text-anchor="middle" font-size="10" fill="#666">Sapt. 19 / 2026</text>
    </svg>
    <div class="d-flex gap-4 mt-2">
      <div class="d-flex align-items-center gap-1"><div style="width:12px;height:12px;background:#0d6efd"></div><small>C25/30 XC2</small></div>
      <div class="d-flex align-items-center gap-1"><div style="width:12px;height:12px;background:#6c757d"></div><small>C30/37 XC3</small></div>
      <div class="d-flex align-items-center gap-1"><div style="width:12px;height:12px;background:#adb5bd"></div><small>C20/25 XC1</small></div>
    </div>
  </div>
</div>
""")

# ── 5. PRODUCTS ────────────────────────────
PAGES["products"] = ("products", "Produse", """
<div class="card">
  <div class="card-header d-flex justify-content-between align-items-center">
    <h5 class="mb-0">Produse</h5>
    <button class="btn btn-primary btn-sm"><i class="fa fa-plus me-1"></i>Produs Nou</button>
  </div>
  <div class="card-body p-0">
    <table class="table table-sm table-striped mb-0">
      <thead><tr><th style="width:130px">Acțiuni</th><th>Nume</th><th>Clasă</th><th>Tip Articol</th><th>Unitate Măsură</th><th>Descriere</th><th>Activ</th></tr></thead>
      <tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Beton C25/30</td><td>C25/30 XC2</td><td>Beton</td><td>m³</td><td>Beton rezistență medie, expunere moderată</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Beton C30/37</td><td>C30/37 XC3</td><td>Beton</td><td>m³</td><td>Beton rezistență ridicată, expunere severă</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Beton C20/25</td><td>C20/25 XC1</td><td>Beton</td><td>m³</td><td>Beton clasă inferioară, interior uscat</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Nisip 0-4</td><td>AGR-NIS-04</td><td>Agregate</td><td>tone</td><td>Nisip natural sortat 0-4mm</td><td><span class="badge bg-secondary">Nu</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Pietriș 4-16</td><td>AGR-PIE-16</td><td>Agregate</td><td>tone</td><td>Pietriș sortat 4-16mm</td><td><span class="badge bg-success">Da</span></td></tr>
      </tbody>
    </table>
  </div>
</div>
""")

# ── 6. PRODUCT MODAL ───────────────────────
PAGES["product-modal"] = ("products", "Modal Produs — Beton C25/30", """
<div class="mock-modal">
  <div class="modal-header d-flex justify-content-between">
    <h5 class="modal-title">Editare Produs — Beton C25/30</h5>
    <button class="btn-close"></button>
  </div>
  <div class="modal-body">
    <div class="row g-3 mb-3">
      <div class="col-md-6"><label class="form-label">Nume <span class="text-danger">*</span></label><input type="text" class="form-control" value="Beton C25/30"/></div>
      <div class="col-md-6"><label class="form-label">Clasă <span class="text-danger">*</span></label><input type="text" class="form-control" value="C25/30 XC2"/></div>
    </div>
    <div class="row g-3 mb-3">
      <div class="col-md-6"><label class="form-label">Tip Articol <span class="text-danger">*</span></label><select class="form-select"><option>Beton</option><option>Agregate</option><option>Aditivi</option></select></div>
      <div class="col-md-6"><label class="form-label">Unitate de Măsură <span class="text-danger">*</span></label><select class="form-select"><option>m³</option><option>tone</option><option>kg</option></select></div>
    </div>
    <div class="mb-3"><label class="form-label">Descriere</label><input type="text" class="form-control" value="Beton rezistență medie, expunere moderată"/></div>
    <div class="mb-3 form-check"><input type="checkbox" class="form-check-input" id="ia" checked/><label class="form-check-label" for="ia">Activ</label></div>

    <div class="form-section-title">Rețetă (Bill of Materials)</div>
    <table class="table table-sm table-bordered">
      <thead><tr><th>Material</th><th>Unitate Măsură</th><th>Cantitate</th><th style="width:60px">Del.</th></tr></thead>
      <tbody>
        <tr><td><select class="form-select form-select-sm"><option>Ciment Portland CEM I 42.5</option></select></td><td><select class="form-select form-select-sm"><option>kg</option></select></td><td><input type="number" class="form-control form-control-sm" value="320"/></td><td><button class="btn btn-outline-danger btn-xs"><i class="fa fa-trash"></i></button></td></tr>
        <tr><td><select class="form-select form-select-sm"><option>Nisip 0-4</option></select></td><td><select class="form-select form-select-sm"><option>kg</option></select></td><td><input type="number" class="form-control form-control-sm" value="780"/></td><td><button class="btn btn-outline-danger btn-xs"><i class="fa fa-trash"></i></button></td></tr>
        <tr><td><select class="form-select form-select-sm"><option>Pietriș 4-16</option></select></td><td><select class="form-select form-select-sm"><option>kg</option></select></td><td><input type="number" class="form-control form-control-sm" value="950"/></td><td><button class="btn btn-outline-danger btn-xs"><i class="fa fa-trash"></i></button></td></tr>
        <tr><td><select class="form-select form-select-sm"><option>Apă</option></select></td><td><select class="form-select form-select-sm"><option>litri</option></select></td><td><input type="number" class="form-control form-control-sm" value="175"/></td><td><button class="btn btn-outline-danger btn-xs"><i class="fa fa-trash"></i></button></td></tr>
      </tbody>
    </table>
    <button class="btn btn-sm btn-success"><i class="fa fa-plus me-1"></i>Adaugă material</button>
  </div>
  <div class="modal-footer justify-content-end gap-2">
    <button class="btn btn-secondary btn-sm">Închide</button>
    <button class="btn btn-primary btn-sm"><i class="fa fa-check me-1"></i>Salvează</button>
  </div>
</div>
""")

# ── 7. PARTNERS ────────────────────────────
PAGES["partners"] = ("partners", "Parteneri", """
<div class="card mb-4">
  <div class="card-header d-flex justify-content-between align-items-center">
    <h5 class="mb-0">Parteneri</h5>
    <button class="btn btn-primary btn-sm"><i class="fa fa-plus me-1"></i>Partener Nou</button>
  </div>
  <div class="card-body p-0">
    <table class="table table-sm table-striped mb-0">
      <thead><tr><th style="width:130px">Acțiuni</th><th>Nume</th></tr></thead>
      <tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>SC Construct SRL</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Alfa Construct SA</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Beta Infra SRL</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Gamma Build SRL</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Delta Invest SA</td></tr>
      </tbody>
    </table>
  </div>
</div>
<div class="card" style="max-width:440px">
  <div class="card-header d-flex justify-content-between"><h6 class="mb-0">Partener Nou</h6><button class="btn-close"></button></div>
  <div class="card-body"><label class="form-label">Nume <span class="text-danger">*</span></label><input type="text" class="form-control" placeholder="ex: SC Construct SRL"/></div>
  <div class="card-footer d-flex justify-content-end gap-2">
    <button class="btn btn-secondary btn-sm">Închide</button>
    <button class="btn btn-primary btn-sm"><i class="fa fa-check me-1"></i>Salvează</button>
  </div>
</div>
""")

# ── 8. CARS ────────────────────────────────
PAGES["cars"] = ("cars", "Automobile", """
<div class="card">
  <div class="card-header d-flex justify-content-between align-items-center">
    <h5 class="mb-0">Automobile</h5>
    <button class="btn btn-primary btn-sm"><i class="fa fa-plus me-1"></i>Autovehicul Nou</button>
  </div>
  <div class="card-body p-0">
    <table class="table table-sm table-striped mb-0">
      <thead><tr><th style="width:130px">Acțiuni</th><th>Nr. Înmatriculare</th><th>Capacitate (m³)</th><th>Activ</th></tr></thead>
      <tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>B 22 XYZ</td><td>8</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>B 33 ABC</td><td>8</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>IF 44 DEF</td><td>10</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>IF 55 GHI</td><td>10</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>B 77 MNO</td><td>8</td><td><span class="badge bg-secondary">Nu</span></td></tr>
      </tbody>
    </table>
  </div>
</div>
""")

# ── 9. DRIVERS ─────────────────────────────
PAGES["drivers"] = ("drivers", "Șoferi", """
<div class="card">
  <div class="card-header d-flex justify-content-between align-items-center">
    <h5 class="mb-0">Șoferi</h5>
    <button class="btn btn-primary btn-sm"><i class="fa fa-plus me-1"></i>Șofer Nou</button>
  </div>
  <div class="card-body p-0">
    <table class="table table-sm table-striped mb-0">
      <thead><tr><th style="width:130px">Acțiuni</th><th>Nume</th><th>Prenume</th><th>Telefon</th><th>Activ</th></tr></thead>
      <tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Dinu</td><td>Gheorghe</td><td>0721 001 001</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Mihai</td><td>Vasile</td><td>0722 002 002</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Rotaru</td><td>Ion</td><td>0723 003 003</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Popa</td><td>Marius</td><td>0724 004 004</td><td><span class="badge bg-success">Da</span></td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog me-1"></i>Acțiuni</button></td><td>Vasile</td><td>Florin</td><td>0725 005 005</td><td><span class="badge bg-secondary">Nu</span></td></tr>
      </tbody>
    </table>
  </div>
</div>
""")

# ── 10. NOMENCLATURE ───────────────────────
PAGES["nomenclature"] = ("nomenclature", "Nomenclatoare", """
<div class="row g-3">
  <div class="col-md-6">
    <div class="card">
      <div class="card-header d-flex justify-content-between align-items-center"><h6 class="mb-0">Elemente Turnare</h6><button class="btn btn-primary btn-xs"><i class="fa fa-plus me-1"></i>Nou</button></div>
      <div class="card-body p-0"><table class="table table-sm mb-0"><thead><tr><th>Acțiuni</th><th>Nume</th></tr></thead><tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Fundație</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Stâlp</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Grindă</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Placă</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Panou prefabricat</td></tr>
      </tbody></table></div>
    </div>
  </div>
  <div class="col-md-6">
    <div class="card">
      <div class="card-header d-flex justify-content-between align-items-center"><h6 class="mb-0">Stări</h6><button class="btn btn-primary btn-xs"><i class="fa fa-plus me-1"></i>Nou</button></div>
      <div class="card-body p-0"><table class="table table-sm mb-0"><thead><tr><th>Acțiuni</th><th>Denumire</th><th>Culoare</th><th>Tip</th></tr></thead><tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Inregistrat</td><td><div style="width:18px;height:18px;background:#ffc107;border-radius:4px"></div></td><td>Comandă</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Confirmat</td><td><div style="width:18px;height:18px;background:#0d6efd;border-radius:4px"></div></td><td>Comandă</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>In livrare</td><td><div style="width:18px;height:18px;background:#198754;border-radius:4px"></div></td><td>Comandă</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Finalizat</td><td><div style="width:18px;height:18px;background:#6c757d;border-radius:4px"></div></td><td>Ambele</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Anulat</td><td><div style="width:18px;height:18px;background:#dc3545;border-radius:4px"></div></td><td>Comandă</td></tr>
      </tbody></table></div>
    </div>
  </div>
  <div class="col-md-6">
    <div class="card">
      <div class="card-header d-flex justify-content-between align-items-center"><h6 class="mb-0">Unități de Măsură</h6><button class="btn btn-primary btn-xs"><i class="fa fa-plus me-1"></i>Nou</button></div>
      <div class="card-body p-0"><table class="table table-sm mb-0"><thead><tr><th>Acțiuni</th><th>Nume</th></tr></thead><tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>m³ (metru cub)</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>tone</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>kg (kilogram)</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>litri</td></tr>
      </tbody></table></div>
    </div>
  </div>
  <div class="col-md-6">
    <div class="card">
      <div class="card-header d-flex justify-content-between align-items-center"><h6 class="mb-0">Mențiuni</h6><button class="btn btn-primary btn-xs"><i class="fa fa-plus me-1"></i>Nou</button></div>
      <div class="card-body p-0"><table class="table table-sm mb-0"><thead><tr><th>Acțiuni</th><th>Text</th><th>Stație</th></tr></thead><tbody>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Revizie programată agregat – 14:00</td><td>Stație Nord</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Verificare pompă</td><td>Stație Nord</td></tr>
        <tr><td><button class="btn btn-primary btn-xs dropdown-toggle"><i class="fa fa-cog"></i></button></td><td>Personal redus vineri</td><td>Toate</td></tr>
      </tbody></table></div>
    </div>
  </div>
</div>
""")

# ─────────────────────────────────────────────
# GENERARE FISIERE
# ─────────────────────────────────────────────
for filename, (active_menu, title, body) in PAGES.items():
    html = wrap(active_menu, title, body)
    path = os.path.join(OUT, f"{filename}.html")
    with open(path, "w", encoding="utf-8") as f:
        f.write(html)
    print(f"  OK  {filename}.html")

print(f"\nGata! {len(PAGES)} fisiere generate in:\n  {OUT}")
print("\nPasi urmatori:")
print("  1. cd", OUT)
print("  2. python -m http.server 8080")
print("  3. In Figma → Plugin html.to.design → importa fiecare URL:")
for name in PAGES:
    print(f"       http://localhost:8080/{name}.html")
