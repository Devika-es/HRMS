import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-dashboard-shell',
  standalone: false,
  template: '<div></div>'
})
export class DashboardShellComponent implements OnInit {
  constructor(
    private tokenService: TokenService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.router.navigateByUrl(this.tokenService.getDashboardRoute());
  }
}
