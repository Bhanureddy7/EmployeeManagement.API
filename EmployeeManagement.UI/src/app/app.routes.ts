import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { mustChangePasswordGuard } from './core/guards/must-change-password.guard';
import { roleGuard } from './core/guards/role.guard';
import { selfOrManagementGuard } from './core/guards/self-or-management.guard';
import {
  ADMIN_ONLY_ROLES,
  ALL_USER_ROLES,
  MANAGEMENT_READ_ROLES,
  TEAM_ATTENDANCE_ROLES,
  TEAM_LEAVE_ROLES,
  WRITE_ROLES
} from './core/utils/role.util';
import { Login } from './features/auth/login/login';
import { Dashboard } from './features/dashboard/dashboard/dashboard';
import { DepartmentDetails } from './features/departments/department-details/department-details';
import { DepartmentForm } from './features/departments/department-form/department-form';
import { DepartmentList } from './features/departments/department-list/department-list';
import { DesignationDetails } from './features/designations/designation-details/designation-details';
import { DesignationForm } from './features/designations/designation-form/designation-form';
import { DesignationList } from './features/designations/designation-list/designation-list';
import { EmployeeDetails } from './features/employees/employee-details/employee-details';
import { EmployeeForm } from './features/employees/employee-form/employee-form';
import { EmployeeList } from './features/employees/employee-list/employee-list';
import { AllAttendanceComponent } from './features/attendance/all-attendance/all-attendance';
import { MyAttendanceComponent } from './features/attendance/my-attendance/my-attendance';
import { TeamAttendanceComponent } from './features/attendance/team-attendance/team-attendance';
import { AllLeaves } from './features/leaves/all-leaves/all-leaves';
import { MyLeaves } from './features/leaves/my-leaves/my-leaves';
import { TeamLeaves } from './features/leaves/team-leaves/team-leaves';
import { Settings } from './features/settings/settings';
import { UserFormComponent } from './features/users/user-form/user-form';
import { UserListComponent } from './features/users/user-list/user-list';
import { AppLayout } from './layout/app-layout/app-layout';

export const routes: Routes = [
  {
    path: 'login',
    component: Login,
    title: 'Sign In - Employee Management'
  },
  {
    path: '',
    component: AppLayout,
    canActivate: [authGuard],
    canActivateChild: [mustChangePasswordGuard],
    children: [
      {
        path: 'dashboard',
        component: Dashboard,
        title: 'Dashboard - Employee Management'
      },
      {
        path: 'employees',
        component: EmployeeList,
        canActivate: [roleGuard],
        data: { roles: MANAGEMENT_READ_ROLES, fallbackRoute: '/dashboard' },
        title: 'Employees - Employee Management'
      },
      {
        path: 'employees/new',
        component: EmployeeForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/employees' },
        title: 'Add Employee - Employee Management'
      },
      {
        path: 'employees/:id',
        component: EmployeeDetails,
        canActivate: [selfOrManagementGuard],
        title: 'Employee Details - Employee Management'
      },
      {
        path: 'employees/:id/edit',
        component: EmployeeForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/employees' },
        title: 'Edit Employee - Employee Management'
      },
      {
        path: 'departments',
        component: DepartmentList,
        canActivate: [roleGuard],
        data: { roles: MANAGEMENT_READ_ROLES, fallbackRoute: '/dashboard' },
        title: 'Departments - Employee Management'
      },
      {
        path: 'departments/new',
        component: DepartmentForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/departments' },
        title: 'Add Department - Employee Management'
      },
      {
        path: 'departments/:id',
        component: DepartmentDetails,
        canActivate: [roleGuard],
        data: { roles: MANAGEMENT_READ_ROLES, fallbackRoute: '/dashboard' },
        title: 'Department Details - Employee Management'
      },
      {
        path: 'departments/:id/edit',
        component: DepartmentForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/departments' },
        title: 'Edit Department - Employee Management'
      },
      {
        path: 'designations',
        component: DesignationList,
        canActivate: [roleGuard],
        data: { roles: MANAGEMENT_READ_ROLES, fallbackRoute: '/dashboard' },
        title: 'Designations - Employee Management'
      },
      {
        path: 'designations/new',
        component: DesignationForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/designations' },
        title: 'Add Designation - Employee Management'
      },
      {
        path: 'designations/:id',
        component: DesignationDetails,
        canActivate: [roleGuard],
        data: { roles: MANAGEMENT_READ_ROLES, fallbackRoute: '/dashboard' },
        title: 'Designation Details - Employee Management'
      },
      {
        path: 'designations/:id/edit',
        component: DesignationForm,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/designations' },
        title: 'Edit Designation - Employee Management'
      },
      {
        path: 'leaves/my',
        component: MyLeaves,
        canActivate: [roleGuard],
        data: { roles: ALL_USER_ROLES, fallbackRoute: '/dashboard' },
        title: 'My Leaves - Employee Management'
      },
      {
        path: 'leaves/team',
        component: TeamLeaves,
        canActivate: [roleGuard],
        data: { roles: TEAM_LEAVE_ROLES, fallbackRoute: '/dashboard' },
        title: 'Team Leaves - Employee Management'
      },
      {
        path: 'leaves/all',
        component: AllLeaves,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/dashboard' },
        title: 'All Leaves - Employee Management'
      },
      {
        path: 'attendance/my',
        component: MyAttendanceComponent,
        canActivate: [roleGuard],
        data: { roles: ALL_USER_ROLES, fallbackRoute: '/dashboard' },
        title: 'My Attendance - Employee Management'
      },
      {
        path: 'attendance/team',
        component: TeamAttendanceComponent,
        canActivate: [roleGuard],
        data: { roles: TEAM_ATTENDANCE_ROLES, fallbackRoute: '/dashboard' },
        title: 'Team Attendance - Employee Management'
      },
      {
        path: 'attendance/all',
        component: AllAttendanceComponent,
        canActivate: [roleGuard],
        data: { roles: WRITE_ROLES, fallbackRoute: '/dashboard' },
        title: 'All Attendance - Employee Management'
      },
      {
        path: 'users',
        component: UserListComponent,
        canActivate: [roleGuard],
        data: { roles: ADMIN_ONLY_ROLES, fallbackRoute: '/dashboard' },
        title: 'User Management - Employee Management'
      },
      {
        path: 'users/new',
        component: UserFormComponent,
        canActivate: [roleGuard],
        data: { roles: ADMIN_ONLY_ROLES, fallbackRoute: '/users' },
        title: 'Create User - Employee Management'
      },
      {
        path: 'users/:id/edit',
        component: UserFormComponent,
        canActivate: [roleGuard],
        data: { roles: ADMIN_ONLY_ROLES, fallbackRoute: '/users' },
        title: 'Edit User - Employee Management'
      },
      {
        path: 'settings',
        component: Settings,
        title: 'Settings - Employee Management'
      },
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard'
      }
    ]
  },
  {
    path: '**',
    redirectTo: 'login'
  }
];
