pipeline {
    agent any

    stages {
        stage('Build') {
            steps {
                bat 'dotnet build EmployeeManagement.sln'
            }
        }

        stage('Unit Tests') {
            steps {
                bat 'dotnet test EmployeeManagement.BusinessLogic.Tests/EmployeeManagement.BusinessLogic.Tests.csproj --no-build --verbosity normal'
            }
        }

        stage('Frontend Install') {
            steps {
                dir('EmployeeManagement.UI') {
                    bat 'npm ci'
                }
            }
        }

        stage('Frontend Unit Tests') {
            steps {
                dir('EmployeeManagement.UI') {
                    bat 'npm test -- --watch=false'
                }
            }
        }

        stage('Frontend Production Build') {
            steps {
                dir('EmployeeManagement.UI') {
                    bat 'npm run build'
                }
            }
        }
    }

    post {
        success {
            echo 'Employee Management System pipeline succeeded!'
        }
        failure {
            echo 'Employee Management System pipeline failed. Check the console output for details.'
        }
    }
}
