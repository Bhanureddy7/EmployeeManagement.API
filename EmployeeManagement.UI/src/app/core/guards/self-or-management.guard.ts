import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { MANAGEMENT_READ_ROLES, hasAnyRole } from '../utils/role.util';

export const selfOrManagementGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  const currentUser = authService.currentUser();
  if (hasAnyRole(currentUser, MANAGEMENT_READ_ROLES)) {
    return true;
  }

  const requestedId = Number(route.paramMap.get('id'));
  if (
    Number.isInteger(requestedId) &&
    requestedId > 0 &&
    currentUser?.employeeId != null &&
    requestedId === currentUser.employeeId
  ) {
    return true;
  }

  return router.createUrlTree(['/dashboard']);
};
