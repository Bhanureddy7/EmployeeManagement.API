pipeline {
    agent any

    stages {
        stage('Checkout') {
            steps {
                checkout scm
            }
        }

        stage('Build') {
            steps {
                bat 'dotnet build EmployeeManagement.sln'
            }
        }

        stage('Unit Tests') {
            steps {
                bat 'dotnet test EmployeeManagement.sln --no-build'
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
