import { Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Notification } from './notification.service';

@Injectable({
  providedIn: 'root'
})
 export class SignalRService {
  private hubConnection: signalR.HubConnection | null = null;
  private reconnectAttempts = 0;
  private maxReconnectAttempts = 5;
  
  // Signals
  isConnected = signal<boolean>(false);
  connectionState = signal<string>('Disconnected');
  
  // Callbacks
  private onNotificationReceived: ((notification: Notification) => void) | null = null;

  constructor() {
    console.log('🔌 [SignalRService] Service initialized');
  }

  // Start SignalR connection
  async startConnection(token: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === signalR.HubConnectionState.Connected) {
      console.log('🔌 [SignalRService] Already connected');
      return;
    }

    try {
      console.log('🔌 [SignalRService] Building connection...');
      
      this.hubConnection = new signalR.HubConnectionBuilder()
        .withUrl('http://localhost:5171/notificationHub', {
          accessTokenFactory: () => token,
          skipNegotiation: false,
          transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.ServerSentEvents | signalR.HttpTransportType.LongPolling
        })
        .withAutomaticReconnect({
          nextRetryDelayInMilliseconds: (retryContext: signalR.RetryContext) => {
            if (retryContext.previousRetryCount < 5) {
              return Math.min(1000 * Math.pow(2, retryContext.previousRetryCount), 30000);
            }
            return null; // Stop reconnecting after 5 attempts
          }
        })
        .configureLogging(signalR.LogLevel.Information)
        .build();

      // Setup event handlers
      this.setupEventHandlers();

      // Start connection
      await this.hubConnection.start();
      
      this.isConnected.set(true);
      this.connectionState.set('Connected');
      this.reconnectAttempts = 0;
      
      console.log('✅ [SignalRService] Connected to SignalR hub');
    } catch (error) {
      console.error('❌ [SignalRService] Error starting connection:', error);
      this.isConnected.set(false);
      this.connectionState.set('Disconnected');
      
      // Retry connection
      if (this.reconnectAttempts < this.maxReconnectAttempts) {
        this.reconnectAttempts++;
        const delay = Math.min(1000 * Math.pow(2, this.reconnectAttempts), 30000);
        console.log(`🔄 [SignalRService] Retrying connection in ${delay}ms (attempt ${this.reconnectAttempts}/${this.maxReconnectAttempts})`);
        setTimeout(() => this.startConnection(token), delay);
      }
    }
  }

  // Setup event handlers
  private setupEventHandlers(): void {
    if (!this.hubConnection) return;

    // Handle incoming notifications
    this.hubConnection.on('ReceiveNotification', (notification: Notification) => {
      console.log('📨 [SignalRService] Received notification:', notification);
      
      if (this.onNotificationReceived) {
        this.onNotificationReceived(notification);
      }
    });

    // Handle reconnecting
    this.hubConnection.onreconnecting((error) => {
      console.log('🔄 [SignalRService] Reconnecting...', error);
      this.isConnected.set(false);
      this.connectionState.set('Reconnecting');
    });

    // Handle reconnected
    this.hubConnection.onreconnected((connectionId) => {
      console.log('✅ [SignalRService] Reconnected with connectionId:', connectionId);
      this.isConnected.set(true);
      this.connectionState.set('Connected');
      this.reconnectAttempts = 0;
    });

    // Handle closed
    this.hubConnection.onclose((error) => {
      console.log('🔌 [SignalRService] Connection closed', error);
      this.isConnected.set(false);
      this.connectionState.set('Disconnected');
    });
  }

  // Register callback for notifications
  onNotification(callback: (notification: Notification) => void): void {
    this.onNotificationReceived = callback;
  }

  // Stop connection
  async stopConnection(): Promise<void> {
    if (this.hubConnection) {
      try {
        await this.hubConnection.stop();
        console.log('🔌 [SignalRService] Connection stopped');
      } catch (error) {
        console.error('❌ [SignalRService] Error stopping connection:', error);
      } finally {
        this.hubConnection = null;
        this.isConnected.set(false);
        this.connectionState.set('Disconnected');
      }
    }
  }

  // Get connection state
  getConnectionState(): string {
    return this.hubConnection?.state ?? 'Disconnected';
  }
}
